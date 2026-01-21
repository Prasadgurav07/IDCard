using System.ComponentModel.DataAnnotations;
namespace TEST.Models
{
   

    public class Student
    {
        public int Id { get; set; }

        [Required]
        public string? Name { get; set; }

        public int Age { get; set; }

        public bool Type { get; set; }

        public string? ImagePath { get; set; }   // Image file path
    }
}
