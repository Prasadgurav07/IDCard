using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using TEST.Data;
using TEST.Models;
public class StudentsController : Controller
{
    private readonly AppDbContext _context;

    public StudentsController(AppDbContext context)
    {
        _context = context;
    }

    // READ
    public IActionResult Index()
    {
        return View(_context.Students
                    .OrderBy(s => s.Age)
                    .ToList());

    }

    // CREATE - GET
    public IActionResult Create()
    {
        return View();
    }

    // CREATE - POST
    [HttpPost]
    public IActionResult Create(Student student)
    {
        var entity = new Student
        {
            Name = student.Name,
            Age = student.Age,
            Type = student.Type
        };

        _context.Students.Add(entity);
        _context.SaveChanges();

        return RedirectToAction("Index");
    }
    [HttpPost]
    public IActionResult Upload(IFormFile file,int id)
    {
        if (file == null || file.Length == 0)
        {
            ModelState.AddModelError("", "Please select a file");
            return View();
        }

        // 📁 Create folder if not exists
        string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

        if (!Directory.Exists(uploadsFolder))
            Directory.CreateDirectory(uploadsFolder);

        // 📝 Unique file name
        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(file.FileName);
        string filePath = Path.Combine(uploadsFolder, fileName);

        // 💾 Save file
        using (var stream = new FileStream(filePath, FileMode.Create))
        {
            file.CopyTo(stream);
        }
        var stud = _context.Students.Find(id);
        if (stud != null)
        {
            // ✅ Update existing record
            stud.ImagePath = "/uploads/" + fileName;

            _context.Students.Update(stud); // optional
            _context.SaveChanges();
        }
        else
        {
            Console.WriteLine("Id Not Found");
        }


        return RedirectToAction("Index");
    }


    // EDIT - GET
    public IActionResult Edit(int id)
    {
        var student = _context.Students.Find(id);
        return View(student);
    }

    // EDIT - POST
    [HttpPost]
    public IActionResult Edit(Student student)
    {
        _context.Students.Update(student);
        _context.SaveChanges();
        return RedirectToAction("Index");
    }

    // DELETE
    public IActionResult Delete(int id)
    {
        var student = _context.Students.Find(id);
        _context.Students.Remove(student);
        _context.SaveChanges();
        return RedirectToAction("Index");
    }


    public IActionResult UploadExcel()
    {
        return View();
    }
    

    [HttpPost]
    public IActionResult UploadExcel(IFormFile file)
    {
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        if (file == null || file.Length == 0)
        {
            ViewBag.Error = "Please upload an Excel file";
            return View();
        }

        List<string> expectedColumns = new List<string> { "Name", "Age", "Type" };

        using var stream = new MemoryStream();
        file.CopyTo(stream);
        stream.Position = 0;

        using var package = new ExcelPackage(stream);
        var sheet = package.Workbook.Worksheets[0];

        int rowCount = sheet.Dimension.Rows;
        int colCount = sheet.Dimension.Columns;

        // 🔹 Build column map (Header → Index)
        Dictionary<string, int> columnMap =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (int col = 1; col <= colCount; col++)
        {
            var header = sheet.Cells[1, col].Text.Trim();
            if (!columnMap.ContainsKey(header))
                columnMap.Add(header, col);
        }

        // 🔹 Validate required columns
        foreach (var col in expectedColumns)
        {
            if (!columnMap.ContainsKey(col))
            {
                ViewBag.Error = $"Missing column: {col}";
                return View();
            }
        }

        // 🔹 Insert data
        for (int row = 2; row <= rowCount; row++)
        {
            string typeText = sheet.Cells[row, columnMap["Type"]].Text.Trim();

            bool typeBit;
            if (typeText.Equals("Employee", StringComparison.OrdinalIgnoreCase))
                typeBit = true;   // 1
            else if (typeText.Equals("Student", StringComparison.OrdinalIgnoreCase))
                typeBit = false;  // 0
            else
                continue; // skip invalid row (or throw error)

            var student = new Student
            {
                Name = sheet.Cells[row, columnMap["Name"]].Text,
                Age = int.Parse(sheet.Cells[row, columnMap["Age"]].Text),
                Type = typeBit
            };

            _context.Students.Add(student);
        }

        _context.SaveChanges();
        return RedirectToAction("Index");
    }

}
