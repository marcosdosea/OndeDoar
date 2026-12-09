using System;
using System.Collections.Generic;

namespace OndeDoarWeb.Models
{
    /// <summary>
    /// Uma linha da tabela da Tela_22 (Manter Avaliação).
    /// </summary>
    public class ManterAvaliacaoAdminItemViewModel
    {
        public int Id { get; set; }

        public string NomeDoador { get; set; } = ManterAvaliacaoAdminViewModel.DoadorAnonimo;

        public string NomeInstituicao { get; set; } = string.Empty;

        public float Nota { get; set; }

        public string? Comentario { get; set; }

        public DateTime Data { get; set; }

        /// <summary>Nota arredondada para 0 a 5 estrelas preenchidas.</summary>
        public int Estrelas =>
            Math.Clamp((int)Math.Round(Nota, MidpointRounding.AwayFromZero), 0, 5);

        /// <summary>"hoje", "ontem", "há N dias" ou a data completa após 30 dias.</summary>
        public string DataRelativa(DateTime agora)
        {
            var dias = (agora.Date - Data.Date).Days;

            if (dias <= 0) return "hoje";
            if (dias == 1) return "ontem";
            if (dias < 30) return $"há {dias} dias";
            return Data.ToString("dd/MM/yyyy");
        }
    }

    /// <summary>
    /// Dados da Tela_22 (Manter Avaliação): indicadores, filtros e lista.
    /// </summary>
    public class ManterAvaliacaoAdminViewModel
    {
        public const string DoadorAnonimo = "Perfil anônimo";

        public const string FaixaTodas = "todas";
        public const string FaixaBaixas = "baixas";   // até 2 estrelas
        public const string FaixaMedias = "medias";   // acima de 2 e abaixo de 4
        public const string FaixaAltas = "altas";     // 4 estrelas ou mais

        public const string OrdemRecentes = "recentes";
        public const string OrdemAntigas = "antigas";
        public const string OrdemMaiorNota = "maior";
        public const string OrdemMenorNota = "menor";

        public IReadOnlyList<ManterAvaliacaoAdminItemViewModel> Itens { get; set; } =
            Array.Empty<ManterAvaliacaoAdminItemViewModel>();

        public string? Busca { get; set; }

        public string Faixa { get; set; } = FaixaTodas;

        public string Ordem { get; set; } = OrdemRecentes;

        // Indicadores: sempre calculados sobre todas as avaliações, sem filtro.
        public int TotalPublicadas { get; set; }

        public float NotaMedia { get; set; }

        public int TotalNotasBaixas { get; set; }
    }
}