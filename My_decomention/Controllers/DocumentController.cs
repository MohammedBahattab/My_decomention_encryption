using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using My_decomention.Data;

namespace My_decomention.Controllers
{
    public class DocumentController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

     
        private readonly byte[] _encryptionKey = System.Text.Encoding.UTF8.GetBytes("1234567890123456");

        public DocumentController(ApplicationDbContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        public IActionResult Index()
        {
            if (!User.Identity.IsAuthenticated)
            {
                return RedirectToPage("/Account/Login", new { area = "Identity" });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var documents = _context.Documents
                .Where(d => d.UserId == userId)
                .OrderByDescending(d => d.CreatedAt)
                .ToList();

            return View(documents);
        }

        [HttpGet]
        public IActionResult Create() => View();

        [HttpPost]
        public async Task<IActionResult> Create(Models.Document document, IFormFile frontFile, IFormFile backFile)
        {
            if (!User.Identity.IsAuthenticated) return Challenge();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            document.UserId = userId;

            if (frontFile != null)
                document.FrontImage = await SaveFileAndEncrypt(frontFile);

            if (backFile != null && backFile.Length > 0)
                document.BackImage = await SaveFileAndEncrypt(backFile);
            else
                document.BackImage = null;

            document.CreatedAt = DateTime.Now;

            _context.Add(document);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        // دالة عرض الصورة: تفك التشفير في الذاكرة وترسلها للمتصفح دون حفظها مفكوكة
        [HttpGet]
        public async Task<IActionResult> DisplayImage(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return NotFound();

            var filePath = Path.Combine(_environment.WebRootPath, "uploads", fileName);
            if (!System.IO.File.Exists(filePath)) return NotFound();

            try
            {
                byte[] encryptedBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                byte[] decryptedBytes;

                using (Aes aes = Aes.Create())
                {
                    aes.Key = _encryptionKey;
                    aes.Mode = CipherMode.ECB;
                    aes.Padding = PaddingMode.PKCS7;

                    using (var decryptor = aes.CreateDecryptor())
                    using (var ms = new MemoryStream(encryptedBytes))
                    using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                    using (var resultStream = new MemoryStream())
                    {
                        await cs.CopyToAsync(resultStream);
                        decryptedBytes = resultStream.ToArray();
                    }
                }
                return File(decryptedBytes, "image/jpeg"); // يمكنك تغيير النوع حسب الحاجة
            }
            catch
            {
                return BadRequest("Error decrypting file.");
            }
        }

        // دالة الحفظ مع التشفير
        private async Task<string> SaveFileAndEncrypt(IFormFile file)
        {
            string uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads");
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

            string uniqueFileName = Guid.NewGuid().ToString() + "_" + file.FileName;
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (Aes aes = Aes.Create())
            {
                aes.Key = _encryptionKey;
                aes.Mode = CipherMode.ECB;
                aes.Padding = PaddingMode.PKCS7;

                using (var encryptor = aes.CreateEncryptor())
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                using (var cryptoStream = new CryptoStream(fileStream, encryptor, CryptoStreamMode.Write))
                {
                    await file.CopyToAsync(cryptoStream);
                }
            }
            return uniqueFileName;
        }

        [HttpGet]
        public async Task<IActionResult> Details(int? id)
        {
            if (!User.Identity.IsAuthenticated) return Challenge();
            if (id == null) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var document = await _context.Documents
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (document == null) return NotFound();
            return View(document);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var document = await _context.Documents
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (document != null)
            {
                DeleteImageFile(document.FrontImage);
                DeleteImageFile(document.BackImage);
                _context.Documents.Remove(document);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private void DeleteImageFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            var filePath = Path.Combine(_environment.WebRootPath, "uploads", fileName);
            if (System.IO.File.Exists(filePath)) System.IO.File.Delete(filePath);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var document = await _context.Documents
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (document == null) return NotFound();
            return View(document);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Models.Document document, IFormFile? frontFile, IFormFile? backFile)
        {
            if (id != document.Id) return NotFound();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var existingDoc = await _context.Documents
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id && m.UserId == userId);

            if (existingDoc == null) return NotFound();

            try
            {
                document.UserId = userId;
                document.CreatedAt = existingDoc.CreatedAt;

                if (frontFile != null && frontFile.Length > 0)
                {
                    DeleteImageFile(existingDoc.FrontImage);
                    document.FrontImage = await SaveFileAndEncrypt(frontFile);
                }
                else
                {
                    document.FrontImage = existingDoc.FrontImage;
                }

                if (backFile != null && backFile.Length > 0)
                {
                    DeleteImageFile(existingDoc.BackImage);
                    document.BackImage = await SaveFileAndEncrypt(backFile);
                }
                else
                {
                    document.BackImage = existingDoc.BackImage;
                }

                _context.Update(document);
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!DocumentExists(document.Id)) return NotFound();
                else throw;
            }
            return RedirectToAction(nameof(Index));
        }

        private bool DocumentExists(int id) => _context.Documents.Any(e => e.Id == id);

        [HttpGet]
        public async Task<IActionResult> GetDocumentJson(int id)
        {
            var doc = await _context.Documents.FindAsync(id);
            if (doc == null) return NotFound();

            return Json(new
            {
                title = doc.Title,
                front = doc.FrontImage,
                back = doc.BackImage,
                id = doc.Id
            });
        }
    }
}