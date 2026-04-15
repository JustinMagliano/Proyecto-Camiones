using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using prueba.Data;
using prueba.Models;
using prueba.ViewModels;
using SpreadsheetLight;

namespace prueba.Controllers
{
    [Authorize]
    public class StockCamionesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public StockCamionesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: StockCamiones
        public async Task<IActionResult> Index(string busqConductor,string busqNombre, int pagina = 1)
        {
            Paginador paginador = new Paginador
            {
                paginaActual = pagina,
                cantRegistrosPagina = 10,
            };
            var appDbContext = _context.StockCamions.Include(e => e.camion).Select(e => e);
            if (!string.IsNullOrEmpty(busqNombre))
            {
                appDbContext = appDbContext.Where(e => e.camion.Modelo.Contains(busqNombre));
                paginador.filtros.Add("busqNombre", busqNombre);
            }
            if (!string.IsNullOrEmpty(busqConductor))
            {
                appDbContext = appDbContext.Where(e => e.Conductor.Contains(busqConductor));
                paginador.filtros.Add("busqConductor", busqConductor);
            }
            paginador.cantRegistro = appDbContext.Count();
            appDbContext = appDbContext.Skip(paginador.cantRegistrosPagina * (pagina - 1)).Take(paginador.cantRegistrosPagina);

            vmStockCamiones modelo = new vmStockCamiones
            {
                ListaStockCamiones = await appDbContext.ToListAsync(),
                busqConductor = busqConductor,
                busqNombre = busqNombre,
                paginadorVM = paginador
            };
            return View(modelo);
        }

        public async Task<IActionResult> ImportarExcelStockCamions()
        {
            ViewBag.Error = "Error el archivo excel enviado no es correcto.";

            var archivos = HttpContext.Request.Form.Files;
            if (archivos != null && archivos.Count > 0)
            {
                var archivoExcel = archivos[0];
                if (archivoExcel.Length > 0)
                {
                    var rutaDestino = Path.Combine(_env.WebRootPath, "importaciones");
                    var extArch = Path.GetExtension(archivoExcel.FileName);

                    if (extArch == ".xlsx" || extArch == ".xls")
                    {
                        var archivoDestino = Guid.NewGuid().ToString().Replace("-", "") + extArch;
                        var rutaCompleta = Path.Combine(rutaDestino, archivoDestino);

                        using (var filestream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            archivoExcel.CopyTo(filestream);
                        }

                        SLDocument archXls = new SLDocument(rutaCompleta);
                        if (archXls != null)
                        {
                            List<StockCamion> ListaStockCamions = new List<StockCamion>();

                            int fila = 1;
                            while (!string.IsNullOrEmpty(archXls.GetCellValueAsString(fila, 1)))
                            {
                                StockCamion registros = new StockCamion
                                {
                                    CamionId = archXls.GetCellValueAsInt32(fila, 1),
                                    Fecha = archXls.GetCellValueAsString(fila, 2).Replace(".","-"),
                                    Conductor = archXls.GetCellValueAsString(fila, 3),
                                    Destino = archXls.GetCellValueAsString(fila, 4),
                                    Descripcion = archXls.GetCellValueAsString(fila, 5)
                                };
                                ListaStockCamions.Add(registros);
                                fila++;
                            }

                            if (fila - 1 == ListaStockCamions.Count())
                            {
                                _context.StockCamions.AddRange(ListaStockCamions);
                                _context.SaveChanges();

                                return RedirectToAction(nameof(Index));
                            }
                            else
                            {
                                ViewData["Error"] = "Existen registros en el archivo repetidos.";
                            }
                        }
                    }
                }
            }
            return View("Error");
        }

        // GET: StockCamiones/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var stockCamion = await _context.StockCamions
                .Include(s => s.camion)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (stockCamion == null)
            {
                return NotFound();
            }

            return View(stockCamion);
        }

        // GET: StockCamiones/Create
        public IActionResult Create()
        {
            ViewData["CamionId"] = new SelectList(_context.Camions, "Id", "Modelo");
            return View();
        }

        // POST: StockCamiones/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,CamionId,Fecha,Conductor,Destino,Descripcion")] StockCamion stockCamion)
        {
            if (ModelState.IsValid)
            {
                _context.Add(stockCamion);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CamionId"] = new SelectList(_context.Camions, "Id", "Modelo", stockCamion.CamionId);
            return View(stockCamion);
        }

        // GET: StockCamiones/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var stockCamion = await _context.StockCamions.FindAsync(id);
            if (stockCamion == null)
            {
                return NotFound();
            }

            ViewData["CamionId"] = new SelectList(_context.Camions, "Id", "Modelo", stockCamion.CamionId);
            return View(stockCamion);
        }
            
        // POST: StockCamiones/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
         [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,CamionId,Fecha,Conductor,Destino,Descripcion")] StockCamion stockCamion)
        {
            if (id != stockCamion.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(stockCamion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StockCamionExists(stockCamion.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["CamionId"] = new SelectList(_context.Camions, "Id", "Modelo", stockCamion.CamionId);
            return View(stockCamion);
        }

        private bool StockCamionExists(int id)
        {
            return _context.StockCamions.Any(e => e.Id == id);
        }
        [Authorize(Roles = "ADMIN")]
        public IActionResult Delete_CheckBox(List<int> selectedIds)
        {
            var registrosEliminar = _context.Stocks.Where(s => selectedIds.Contains(s.Id)).ToList();

            if (registrosEliminar.Count > 0)
            {
                _context.Stocks.RemoveRange(registrosEliminar);
                _context.SaveChanges();
            }

            return RedirectToAction("Index");
        }
    }
}
