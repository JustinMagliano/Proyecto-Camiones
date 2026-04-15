using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using prueba.Data;
using prueba.Models;
using prueba.ViewModels;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;

namespace prueba.Controllers
{
    [Authorize]
    public class ProductosController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _env;

        public ProductosController(ApplicationDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // GET: Productos
        public async Task<IActionResult> Index(string busqNombre, int pagina = 1)
        {
            Paginador paginador = new Paginador
            {
                paginaActual = pagina,
                cantRegistrosPagina = 6,
            };
            var appDbContext = _context.Productos.Include(e => e.movimientos).Select(e => e);
            if (!string.IsNullOrEmpty(busqNombre))
            {
                appDbContext = appDbContext.Where(e => e.Nombre.Contains(busqNombre));
                paginador.filtros.Add("busqNombre", busqNombre);
            }
            paginador.cantRegistro = appDbContext.Count();
            appDbContext = appDbContext.Skip(paginador.cantRegistrosPagina * (pagina - 1)).Take(paginador.cantRegistrosPagina);
            vmProductos modelo = new vmProductos
            {
                ListaProductos = await appDbContext.ToListAsync(),
                busqNombre = busqNombre,
                paginadorVM = paginador
            };
            return View(modelo);
        }
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public async Task<IActionResult> ImportarExcel()
        {
            var archivos = HttpContext.Request.Form.Files;
            if (archivos != null && archivos.Count > 0)
            {
                var archivoFoto = archivos[0];
                if (archivoFoto.Length > 0)
                {
                    var rutaDestino = Path.Combine(_env.WebRootPath, "importaciones");
                    Directory.CreateDirectory(rutaDestino);

                    var extArch = Path.GetExtension(archivoFoto.FileName);
                    if (extArch == ".xlsx" || extArch == ".xls")
                    {
                        var archivoDestino = Guid.NewGuid().ToString() + extArch;
                        var rutaCompleta = Path.Combine(rutaDestino, archivoDestino);

                        using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await archivoFoto.CopyToAsync(stream);
                        }
                        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

                        List<Producto> ListaProducto = new List<Producto>();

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
                                string nombre = (ws.Cells[fila, 1].Text);
                                bool existe = _context.Productos.Any(p => p.Nombre == nombre);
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
                                    Producto producto = new Producto
                                    {
                                        Nombre = nombre,
                                        Foto = rutaFoto
                                    };
                                    ListaProducto.Add(producto);
                                    
                                }
                                fila++;
                            }
                            if (fila - 1 == ListaProducto.Count())
                            {
                                _context.Productos.AddRange(ListaProducto);
                                _context.SaveChanges();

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
            ViewBag.ErrorMensaje = "Error el archivo excel enviado no es correcto.";
            return View("Error");
        }
        // GET: Productos/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(m => m.Id == id);
            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        // GET: Productos/Create
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public IActionResult Create()
        {
            return View();
        }

        // POST: Productos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        
        public async Task<IActionResult> Create([Bind("Id,Nombre,Foto")] Producto producto)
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
                        var nombreImagen = $"producto_{Guid.NewGuid()}{ext}";
                        var rutaCompleta = Path.Combine(rutaDestino, nombreImagen);

                        using (var fileStream = new FileStream(rutaCompleta, FileMode.Create))
                        {
                            await archivoFoto.CopyToAsync(fileStream);
                        }
                        producto.Foto = $"/fotografias/{nombreImagen}";
                    }
                }
                _context.Add(producto);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(producto);
        }

        // GET: Productos/Edit/5
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
            {
                return NotFound();
            }
            return View(producto);
        }

        // POST: Productos/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Nombre,Foto")] Producto producto)
        {
            if (id != producto.Id)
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
                            var nombreImagen = $"producto_{Guid.NewGuid()}{ext}";
                            var rutaCompleta = Path.Combine(rutaDestino, nombreImagen);
                            using (var fileStream = new FileStream(rutaCompleta, FileMode.Create))
                            {
                                await archivoFoto.CopyToAsync(fileStream);
                                if (!string.IsNullOrEmpty(producto.Foto))
                                {
                                    var nombreArchivoViejo = Path.GetFileName(producto.Foto);
                                    var rutaFotoVieja = Path.Combine(rutaDestino, nombreArchivoViejo);
                                    if (System.IO.File.Exists(rutaFotoVieja))
                                        System.IO.File.Delete(rutaFotoVieja);
                                }
                                producto.Foto = $"/fotografias/{nombreImagen}";
                            }
                        }
                    }
                    _context.Update(producto);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductoExists(producto.Id))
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
            return View(producto);
        }

        // GET: Productos/Delete/5
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var producto = await _context.Productos
                .FirstOrDefaultAsync(m => m.Id == id);
            if (producto == null)
            {
                return NotFound();
            }

            return View(producto);
        }

        // POST: Productos/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var producto = await _context.Productos.FindAsync(id);
            if (producto != null)
            {
                _context.Productos.Remove(producto);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool ProductoExists(int id)
        {
            return _context.Productos.Any(e => e.Id == id);
        }
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public async Task<IActionResult> Stock_Ingreso(int id)
        {
            var Stock = new Stock();
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
            {return NotFound();}
            Stock.ProductoId = id;
            ViewBag.ProductoNombre = producto.Nombre;
            ViewBag.ProductoFoto = producto.Foto;
            return View(Stock);
        }
        [HttpPost]
        public async Task<IActionResult> Stock_Ingreso(Stock stock)
        {
            if (stock.Cantidad > 0)
            {
                stock.Id = 0;
                _context.Stocks.Add(stock);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            else
            {

            }
            return View(stock);
        }
        [Authorize(Roles = "ADMIN")]/*(Roles = "Admin")*/
        public async Task<IActionResult> Stock_Egreso(int id)
        {
            var Stock = new Stock();
            var producto = await _context.Productos.FindAsync(id);
            if (producto == null)
            { return NotFound(); }
            Stock.ProductoId = id;
            ViewBag.ProductoNombre = producto.Nombre;
            ViewBag.ProductoFoto = producto.Foto;
            return View(Stock);
        }
        [HttpPost]
        public async Task<IActionResult> Stock_Egreso(Stock stock)
        {
            if (stock.Cantidad < 0)
            {
                stock.Id = 0;
                _context.Stocks.Add(stock);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(stock);
        }
    
    }
}
