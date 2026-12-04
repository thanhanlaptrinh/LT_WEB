using System.ComponentModel.DataAnnotations;

namespace LTW09.ViewModels;

public class CategoryFormViewModel
{
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
    [StringLength(100, ErrorMessage = "Tên danh mục không vượt quá 100 ký tự.")]
    [Display(Name = "Tên danh mục")]
    public string Name { get; set; } = "";

    [Required(ErrorMessage = "Vui lòng nhập slug (URL).")]
    [StringLength(100, ErrorMessage = "Slug không vượt quá 100 ký tự.")]
    [RegularExpression(@"^[a-z0-9\-]+$", ErrorMessage = "Slug chỉ gồm chữ thường, số và dấu gạch ngang.")]
    [Display(Name = "Slug (URL)")]
    public string Slug { get; set; } = "";

    [StringLength(500, ErrorMessage = "Mô tả không vượt quá 500 ký tự.")]
    [Display(Name = "Mô tả ngắn")]
    public string? Description { get; set; }

    [Display(Name = "Đang kích hoạt")]
    public bool IsActive { get; set; } = true;
}
