    using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using prueba.Data;
using prueba.Models;
using prueba.ViewModels;
using SpreadsheetLight;

namespace prueba.Controllers
{
    [Authorize(Roles = "ADMIN")]
    public class StocksController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public StocksController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Stocks
        public async Task<IActionResult> Index(string busqNombre, int pagina = 1)
        {
            Paginador paginador = new Paginador
            {
                paginaActual = pagina,
                cantRegistrosPagina = 10,
            };
            var appDbContext = _context.Stocks.Include(e => e.producto).Select(e => e);
            if (!string.IsNullOrEmpty(busqNombre))
            {
                appDbContext = appDbContext.Where(e => e.producto.Nombre.Contains(busqNombre));
                paginador.filtros.Add("busqNombre", busqNombre);
            }
            paginador.cantRegistro = appDbContext.Count();
            appDbContext = appDbContext.Skip(paginador.cantRegistrosPagina * (pagina - 1)).Take(paginador.cantRegistrosPagina);

            vmStocks modelo = new vmStocks
            {
                ListaStock = await appDbContext.ToListAsync(),
                busqNombre = busqNombre,
                paginadorVM = paginador
            };
            return View(modelo);
        }
        //importar excel
        public async Task<IActionResult> ImportarExcelStocks()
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
                            List<Stock> ListaStock = new List<Stock>();

                            int fila = 1;
                            while (!string.IsNullOrEmpty(archXls.GetCellValueAsString(fila, 1)))
                            {
                                Stock registros = new Stock
                                {
                                    ProductoId = archXls.GetCellValueAsInt32(fila, 1),
                                    Cantidad = archXls.GetCellValueAsInt32(fila, 2),
                                    Fecha = archXls.GetCellValueAsString(fila, 3).Replace(".","-"),
                                    Descripcion = archXls.GetCellValueAsString(fila, 4)
                                };
                                ListaStock.Add(registros);
                                fila++;
                            }

                            if (fila - 1 == ListaStock.Count())
                            {
                                _context.Stocks.AddRange(ListaStock);
                                _context.SaveChanges();

                                return RedirectToAction(nameof(Index));
                            }
                            else
                            {
                                ViewBag["Error"] = "Existen registros en el archivo repetidos.";
                            }
                        }
                    }
                }
            }
            return View("Error");
        }

        // GET: Stocks/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var stock = await _context.Stocks
                .Include(s => s.producto)
                .FirstOrDefaultAsync(m => m.Id == id);
            if (stock == null)
            {
                return NotFound();
            }

            return View(stock);
        }

        // GET: Stocks/Create
        public IActionResult Egreso()
        {
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre");
            return View();
        }

        // POST: Stocks/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Egreso([Bind("Id,ProductoId,Cantidad,Fecha,Descripcion")] Stock stock)
        {
            if (ModelState.IsValid)
            {
                _context.Add(stock);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre", stock.ProductoId);
            return View(stock);
        }
        // GET: Stocks/Create
        public IActionResult Ingreso()
        {
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre");
            return View();
        }

        // POST: Stocks/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ingreso([Bind("Id,ProductoId,Cantidad,Fecha,Descripcion")] Stock stock)
        {
            if (ModelState.IsValid)
            {
                _context.Add(stock);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre", stock.ProductoId);
            return View(stock);
        }

        // GET: Stocks/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var stock = await _context.Stocks.FindAsync(id);
            if (stock == null)
            {
                return NotFound();
            }
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre", stock.ProductoId);
            return View(stock);
        }

        // POST: Stocks/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,ProductoId,Cantidad,Fecha,Descripcion")] Stock stock)
        {
            if (id != stock.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(stock);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!StockExists(stock.Id))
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
            ViewData["ProductoId"] = new SelectList(_context.Productos, "Id", "Nombre", stock.ProductoId);
            return View(stock);
        }

        private bool StockExists(int id)
        {
            return _context.Stocks.Any(e => e.Id == id);
        }

        public IActionResult Delete_CheckBox(List<int> selectedIds)
        {
            var registrosEliminar = _context.Stocks.Where(s => selectedIds.Contains(s.Id)).ToList();

            if (registrosEliminar.Count > 0)
            {
                _context.Stocks.RemoveRange(registrosEliminar);
                _context.SaveChanges();
                TempData["Success"] = "Registros eliminados correctamente.";
            }

            return RedirectToAction("Index");
        }

    }
}
