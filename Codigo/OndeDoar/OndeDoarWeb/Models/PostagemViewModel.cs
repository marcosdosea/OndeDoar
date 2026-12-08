using System;
using System.ComponentModel.DataAnnotations;

namespace OndeDoarWeb.Models
{
    public class PostagemViewModel
    {
        [Display(Name = "Código")]
        [Key]
        public uint Id { get; set; }

        [Display(Name = "Título")]
        [Required(ErrorMessage = "O campo {0} é obrigatório.")]
        [StringLength(50, ErrorMessage = "O campo {0} deve ter no máximo {1} caracteres.")]
        public string Titulo { get; set; } = null!;

        [Display(Name = "Data de publicação")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        [Required(ErrorMessage = "O campo {0} é obrigatório.")]
        public DateTime Data { get; set; }

        [Display(Name = "Descrição")]
        [Required(ErrorMessage = "O campo {0} é obrigatório.")]
        [StringLength(250, ErrorMessage = "O campo {0} deve ter no máximo {1} caracteres.")]
        public string Descricao { get; set; } = null!;

        // Definido pelo controller (instituição atual); não vem do formulário.
        [Display(Name = "Instituição")]
        public int InstituicaoId { get; set; }
    }
}