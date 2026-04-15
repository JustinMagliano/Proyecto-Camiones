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
using OfficeOpenXml;
using OfficeOpenXml.Drawing;


namespace prueba.Controllers
{
    [Authorize]
    public class CamionesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public CamionesController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Camiones
        public async Task<IActionResult> Index(string busqMatricula, string busqModelo, int pagina = 1)
        {
            Paginador paginador = new Paginador
            {
                paginaActual = pagina,
                cantRegistrosPagina = 6,
            };
            var appDbContext = _context.Camions.Include(e => e.traslados).Select(e => e);
            if (!string.IsNullOrEmpty(busqModelo))
            {
                appDbContext = appDbContext.Where(e => e.Modelo.Contains(busqModelo));
                paginador.filtros.Add("busqModelo", busqModelo);
            }
            if (!string.IsNullOrEmpty(busqMatricula))
            {
                appDbContext = appDbContext.Where(e=> e.Matricula.Contains(busqMatricula));
                paginador.filtros.Add("busqMatricula", busqMatricula);
            }
            paginador.cantRegistro = appDbContext.Count();
            appDbContext = appDbContext.Skip(paginador.cantRegistrosPagina * (pagina - 1)).Take(paginador.cantRegistrosPagina);
            vmCamion modelo = new vmCamion
            {
                ListaCamiones = await appDbContext.ToListAsync(),
                busqModelo = busqModelo,
                busqMatricula = busqMatricula,
                paginadorVM = paginador
            };
            return View(modelo);
        }
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> ImportarExcel()
        {
            var archivos = HttpContext.Request.Form.Files;
            if (archivos != null && archivos.Count > 0)
            {
                var archivoExcel = archivos[0];
                if (archivoExcel.Length > 0)
                {
                    var rutaDestino = Path.Combine(_env.WebRootPath, "importaciones");
                    Directory.CreateDirectory(rutaDestino);

                    var ext = Path.GetExtension(archivoExcel.FileName);
                    if (ext == ".xlsx" || ext == ".xls")
                    {
                        var nombreArchivo = Guid.NewGuid().ToString() + ext;
                        var rutaCompleta = Path.Combine(rutaDestino, nombreArchivo);

                        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await archivoExcel.CopyToAsync(stream);
                        }

                        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                        var listaCamiones = new List<Camion>();

                        using (var package = new ExcelPackage(new FileInfo(rutaCompleta)))
                        {
                            var ws = package.Workbook.Worksheets[0];
                            var imagenesPorFila = new Dictionary<int, byte[]>();
                            foreach (var dibujo in ws.Drawings)
                            {
                                if (dibujo is ExcelPicture pic)
                                {
                                    int filaImg = pic.From.Row + 1;
                                    imagenesPorFila[filaImg] = pic.Image.ImageBytes;
                                }
                            }

                            int fila = 1;
                            while (!string.IsNullOrEmpty(ws.Cells[fila, 1].Text))
                            {
                                string matricula = ws.Cells[fila, 2].Text;

                                bool existe = _context.Camions.Any(c => c.Matricula == matricula);
                                if (!existe)
                                {
                                    string rutaFoto = null;

                                    if (imagenesPorFila.ContainsKey(fila))
                                    {
                                        var imagenBytes = imagenesPorFila[fila];
                                        var nombreImagen = $"camion_{Guid.NewGuid()}.jpg";
                                        var carpetaImagenes = Path.Combine(_env.WebRootPath, "fotografias");
                                        Directory.CreateDirectory(carpetaImagenes);
                                        var rutaCompletaImagen = Path.Combine(carpetaImagenes, nombreImagen);
                                        System.IO.File.WriteAllBytes(rutaCompletaImagen, imagenBytes);
                                        rutaFoto = $"/fotografias/{nombreImagen}";
                                    }

                                    var camion = new Camion
                                    {
                                        Modelo = ws.Cells[fila, 1].Text,
                                        Matricula = matricula,
                                        Foto = rutaFoto
                                    };

                                    listaCamiones.Add(camion);
                                }
                                fila++;
                            }

                            if (fila - 1 == listaCamiones.Count())
                            {
                                _context.Camions.AddRange(listaCamiones);
                                await _context.SaveChangesAsync();
                                return RedirectToAction(nameof(Index));
                            }
                            else
                            {
                                ViewBag.ErrorMensaje = "Existen registros repetidos en el archivo excel.";
                                return View("Error");
                            }
                        }
                    }
                }
            }

            ViewBag.ErrorMensaje = "El archivo Excel no es válido.";
            return View("Error");
        }

        // GET: Camiones/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var camion = await _context.Camions
                .FirstOrDefaultAsync(m => m.Id == id);
            if (camion == null)
            {
                return NotFound();
            }

            return View(camion);
        }

        // GET: Camiones/Create
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public IActionResult Create()
        {
            return View();
        }

        // POST: Camiones/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Id,Matricula,Modelo,Foto")] Camion camion)
        {
            if (ModelState.IsValid)
            {
                var archivos = HttpContext.Request.Form.Files;
                if (archivos != null && archivos.Count > 0)
                {
                    var archivoFoto = archivos[0];
                    if (archivoFoto.Length > 0)
                    {
                        var rutaDestino = Path.Combine(_env.WebRootPath, "fotografias");
                        Directory.CreateDirectory(rutaDestino);

                        var ext = Path.GetExtension(archivoFoto.FileName);
                        var nombreImagen = $"camion_{Guid.NewGuid()}{ext}";
                        var rutaCompleta = Path.Combine(rutaDestino, nombreImagen);

                        using (var fileStream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await archivoFoto.CopyToAsync(fileStream);
                        }
                        camion.Foto = $"/fotografias/{nombreImagen}";
                    }
                }
                _context.Add(camion);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(camion);
        }

        // GET: Camiones/Edit/5
        [Authorize(Roles = "ADMIN")]/**/
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var camion = await _context.Camions.FindAsync(id);
            if (camion == null)
            {
                return NotFound();
            }
            return View(camion);
        }

        // POST: Camiones/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Matricula,Modelo,Foto")] Camion camion)
        {
            if (id != camion.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var archivos = HttpContext.Request.Form.Files;
                    if (archivos != null && archivos.Count > 0)
                    {
                        var archivoFoto = archivos[0];
                        if (archivoFoto.Length > 0)
                        {
                            var rutaDestino = Path.Combine(_env.WebRootPath, "fotografias");
                            Directory.CreateDirectory(rutaDestino);

                            var ext = Path.GetExtension(archivoFoto.FileName);
                            var nombreImagen = $"camion_{Guid.NewGuid()}{ext}";
                            var rutaCompleta = Path.Combine(rutaDestino, nombreImagen);
                            using (var fileStream = new FileStream(rutaCompleta, FileMode.Create))
                            {
                                await archivoFoto.CopyToAsync(fileStream);
                                if (!string.IsNullOrEmpty(camion.Foto))
                                {
                                    var nombreArchivoViejo = Path.GetFileName(camion.Foto);
                                    var rutaFotoVieja = Path.Combine(rutaDestino, nombreArchivoViejo);
                                    if (System.IO.File.Exists(rutaFotoVieja))
                                        System.IO.File.Delete(rutaFotoVieja);
                                }
                                camion.Foto = $"/fotografias/{nombreImagen}";
                            }
                        }
                    }
                    _context.Update(camion);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CamionExists(camion.Id))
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
            return View(camion);
        }

        // GET: Camiones/Delete/5
        [Authorize(Roles = "ADMIN")]/**/
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var camion = await _context.Camions
                .FirstOrDefaultAsync(m => m.Id == id);
            if (camion == null)
            {
                return NotFound();
            }

            return View(camion);
        }

        // POST: Camiones/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var camion = await _context.Camions.FindAsync(id);
            if (camion != null)
            {
                _context.Camions.Remove(camion);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool CamionExists(int id)
        {
            return _context.Camions.Any(e => e.Id == id);
        }
    }
}
