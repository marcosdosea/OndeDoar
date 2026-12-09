using System.Globalization;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using OndeDoarWeb.Models;

namespace OndeDoarWeb.Controllers
{
    /// <summary>
    /// Tela_22 - Manter Avaliação (painel administrativo).
    /// O administrador analisa as avaliações e remove as irrelevantes ou inadequadas.
    /// </summary>
    // Provisório: sem restrição de acesso até o CSU01 (Autenticar Usuário) existir.
    // Quando houver autenticação, restringir ao perfil Administrador.
    public class ManterAvaliacaoAdminController : Controller
    {
        private readonly IAvaliacaoService avaliacaoService;
        private readonly IDoadorService doadorService;
        private readonly IInstituicaoService instituicaoService;

        public ManterAvaliacaoAdminController(
            IAvaliacaoService avaliacaoService,
            IDoadorService doadorService,
            IInstituicaoService instituicaoService)
        {
            this.avaliacaoService = avaliacaoService;
            this.doadorService = doadorService;
            this.instituicaoService = instituicaoService;
        }

        // GET: ManterAvaliacaoAdmin?busca=abc&faixa=baixas&ordem=maior
        public ActionResult Index(string? busca, string? faixa, string? ordem)
        {
            faixa = NormalizarFaixa(faixa);
            ordem = NormalizarOrdem(ordem);
            busca = string.IsNullOrWhiteSpace(busca) ? null : busca.Trim();

            var nomesDoadores = doadorService.ObterTodos()
                .ToDictionary(d => d.Id, d => d.Nome);
            var nomesInstituicoes = instituicaoService.GetAll()
                .ToDictionary(i => i.Id, i => i.NomeFantasia);

            var todas = avaliacaoService.GetAll()
                .Select(a => new ManterAvaliacaoAdminItemViewModel
                {
                    Id = a.Id,
                    NomeDoador = nomesDoadores.TryGetValue(a.IdDoador, out var doador)
                        ? doador
                        : ManterAvaliacaoAdminViewModel.DoadorAnonimo,
                    NomeInstituicao = nomesInstituicoes.TryGetValue(a.IdInstituicao, out var instituicao)
                        ? instituicao
                        : $"Instituição #{a.IdInstituicao}",
                    Nota = a.Nota,
                    Comentario = a.Comentario,
                    Data = a.Data
                })
                .ToList();

            var filtradas = todas.Where(i => PertenceAFaixa(i.Nota, faixa));

            if (busca != null)
            {
                filtradas = filtradas.Where(i =>
                    Contem(i.Comentario, busca) ||
                    Contem(i.NomeDoador, busca) ||
                    Contem(i.NomeInstituicao, busca));
            }

            var model = new ManterAvaliacaoAdminViewModel
            {
                Itens = Ordenar(filtradas, ordem).ToList(),
                Busca = busca,
                Faixa = faixa,
                Ordem = ordem,
                TotalPublicadas = todas.Count,
                NotaMedia = todas.Count > 0 ? todas.Average(i => i.Nota) : 0f,
                TotalNotasBaixas = todas.Count(i => PertenceAFaixa(i.Nota, ManterAvaliacaoAdminViewModel.FaixaBaixas))
            };

            return View(model);
        }

        // POST: ManterAvaliacaoAdmin/Excluir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Excluir(int id, string? busca, string? faixa, string? ordem)
        {
            if (avaliacaoService.Get(id) == null)
            {
                TempData["Erro"] = "A avaliação não foi encontrada. Ela pode já ter sido excluída.";
            }
            else
            {
                avaliacaoService.Delete(id);
                TempData["Sucesso"] = "Avaliação excluída com sucesso.";
            }

            return RedirectToAction(nameof(Index), new { busca, faixa, ordem });
        }

        // POST: ManterAvaliacaoAdmin/ExcluirSelecionadas
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ExcluirSelecionadas(int[]? ids, string? busca, string? faixa, string? ordem)
        {
            if (ids == null || ids.Length == 0)
            {
                TempData["Erro"] = "Selecione ao menos uma avaliação para excluir.";
                return RedirectToAction(nameof(Index), new { busca, faixa, ordem });
            }

            var excluidas = 0;
            foreach (var id in ids.Distinct())
            {
                if (avaliacaoService.Get(id) == null)
                    continue;

                avaliacaoService.Delete(id);
                excluidas++;
            }

            TempData["Sucesso"] = excluidas == 1
                ? "1 avaliação excluída com sucesso."
                : $"{excluidas} avaliações excluídas com sucesso.";

            return RedirectToAction(nameof(Index), new { busca, faixa, ordem });
        }

        private static string NormalizarFaixa(string? faixa) => faixa switch
        {
            ManterAvaliacaoAdminViewModel.FaixaBaixas => ManterAvaliacaoAdminViewModel.FaixaBaixas,
            ManterAvaliacaoAdminViewModel.FaixaMedias => ManterAvaliacaoAdminViewModel.FaixaMedias,
            ManterAvaliacaoAdminViewModel.FaixaAltas => ManterAvaliacaoAdminViewModel.FaixaAltas,
            _ => ManterAvaliacaoAdminViewModel.FaixaTodas
        };

        private static string NormalizarOrdem(string? ordem) => ordem switch
        {
            ManterAvaliacaoAdminViewModel.OrdemAntigas => ManterAvaliacaoAdminViewModel.OrdemAntigas,
            ManterAvaliacaoAdminViewModel.OrdemMaiorNota => ManterAvaliacaoAdminViewModel.OrdemMaiorNota,
            ManterAvaliacaoAdminViewModel.OrdemMenorNota => ManterAvaliacaoAdminViewModel.OrdemMenorNota,
            _ => ManterAvaliacaoAdminViewModel.OrdemRecentes
        };

        private static bool PertenceAFaixa(float nota, string faixa) => faixa switch
        {
            ManterAvaliacaoAdminViewModel.FaixaBaixas => nota <= 2f,
            ManterAvaliacaoAdminViewModel.FaixaMedias => nota > 2f && nota < 4f,
            ManterAvaliacaoAdminViewModel.FaixaAltas => nota >= 4f,
            _ => true
        };

        private static IEnumerable<ManterAvaliacaoAdminItemViewModel> Ordenar(
            IEnumerable<ManterAvaliacaoAdminItemViewModel> itens, string ordem) => ordem switch
            {
                ManterAvaliacaoAdminViewModel.OrdemAntigas =>
                    itens.OrderBy(i => i.Data).ThenBy(i => i.Id),
                ManterAvaliacaoAdminViewModel.OrdemMaiorNota =>
                    itens.OrderByDescending(i => i.Nota).ThenByDescending(i => i.Data),
                ManterAvaliacaoAdminViewModel.OrdemMenorNota =>
                    itens.OrderBy(i => i.Nota).ThenByDescending(i => i.Data),
                _ =>
                    itens.OrderByDescending(i => i.Data).ThenByDescending(i => i.Id)
            };

        // Busca sem diferenciar maiúsculas/minúsculas nem acentos.
        private static bool Contem(string? texto, string busca) =>
            !string.IsNullOrEmpty(texto) &&
            CultureInfo.InvariantCulture.CompareInfo.IndexOf(
                texto, busca, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }
}