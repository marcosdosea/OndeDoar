using Core.Service;
using Microsoft.AspNetCore.Mvc;
using OndeDoarWeb.Mapper;
using OndeDoarWeb.Models;
using Service;

namespace OndeDoarWeb.Controllers
{
    public class AvaliacaoController : Controller
    {
        // Provisório: enquanto o CSU01 (Autenticar Usuário) não existe, usamos
        // uma instituição e um doador fixos.
        private const int IdInstituicaoProvisorio = 1;
        private const int IdDoadorProvisorio = 1;

        private readonly IAvaliacaoService avaliacaoService;

        public AvaliacaoController(IAvaliacaoService avaliacaoService)
        {
            this.avaliacaoService = avaliacaoService;
        }

        // Quando houver autenticação, trocar pela instituição/doador logados.
        private int ObterIdInstituicao()
        {
            return IdInstituicaoProvisorio;
        }

        private int ObterIdDoador()
        {
            return IdDoadorProvisorio;
        }

        // GET: AvaliacaoController
        public ActionResult Index()
        {
            var avaliacoes = avaliacaoService.GetAll();
            var avaliacoesViewModel = AvaliacaoMapper.ToViewModel(avaliacoes);
            return View(avaliacoesViewModel);
        }

        // GET: AvaliacaoController/Details/5
        public ActionResult Details(int id)
        {
            var avaliacao = avaliacaoService.Get(id);
            if (avaliacao == null)
                return NotFound();

            return View(AvaliacaoMapper.ToViewModel(avaliacao));
        }

        // GET: AvaliacaoController/Create
        public ActionResult Create()
        {
            var avaliacaoViewModel = new AvaliacaoViewModel
            {
                Data = DateTime.Now,
                IdInstituicao = ObterIdInstituicao(),
                IdDoador = ObterIdDoador()
            };
            return View(avaliacaoViewModel);
        }

        // POST: AvaliacaoController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(AvaliacaoViewModel avaliacaoViewModel)
        {
            // Data e vínculos são definidos no servidor: o formulário não os envia
            // e o cliente não deve decidir quem avalia nem qual instituição.
            avaliacaoViewModel.Data = DateTime.Now;
            avaliacaoViewModel.IdInstituicao = ObterIdInstituicao();
            avaliacaoViewModel.IdDoador = ObterIdDoador();

            // Esses campos chegaram zerados do formulário e já geraram erros de
            // validação no binding; como agora estão preenchidos, descartamos os erros.
            ModelState.Remove(nameof(AvaliacaoViewModel.Data));
            ModelState.Remove(nameof(AvaliacaoViewModel.IdInstituicao));
            ModelState.Remove(nameof(AvaliacaoViewModel.IdDoador));

            if (ModelState.IsValid)
            {
                try
                {
                    var avaliacao = AvaliacaoMapper.ToEntity(avaliacaoViewModel);
                    avaliacaoService.Create(avaliacao);
                    return RedirectToAction(nameof(Index));
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            return View(avaliacaoViewModel);
        }

        // GET: AvaliacaoController/Edit/5
        public ActionResult Edit(int id)
        {
            var avaliacao = avaliacaoService.Get(id);
            if (avaliacao == null)
                return NotFound();

            return View(AvaliacaoMapper.ToViewModel(avaliacao));
        }

        // POST: AvaliacaoController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(AvaliacaoViewModel avaliacaoViewModel)
        {
            var avaliacao = avaliacaoService.Get(avaliacaoViewModel.Id);
            if (avaliacao == null)
                return NotFound();

            // Data, instituição e doador não são editáveis: sempre vêm do registro salvo.
            avaliacaoViewModel.Data = avaliacao.Data;
            avaliacaoViewModel.IdInstituicao = avaliacao.IdInstituicao;
            avaliacaoViewModel.IdDoador = avaliacao.IdDoador;

            ModelState.Remove(nameof(AvaliacaoViewModel.Data));
            ModelState.Remove(nameof(AvaliacaoViewModel.IdInstituicao));
            ModelState.Remove(nameof(AvaliacaoViewModel.IdDoador));

            if (ModelState.IsValid)
            {
                try
                {
                    // Atualiza somente o que o usuário pode alterar.
                    avaliacao.Nota = avaliacaoViewModel.Nota;
                    avaliacao.Comentario = avaliacaoViewModel.Comentario;

                    avaliacaoService.Edit(avaliacao);
                    return RedirectToAction(nameof(Index));
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            return View(avaliacaoViewModel);
        }

        // GET: AvaliacaoController/Delete/5
        public ActionResult Delete(int id)
        {
            var avaliacao = avaliacaoService.Get(id);
            if (avaliacao == null)
                return NotFound();

            return View(AvaliacaoMapper.ToViewModel(avaliacao));
        }

        // POST: AvaliacaoController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(AvaliacaoViewModel avaliacaoViewModel)
        {
            avaliacaoService.Delete(avaliacaoViewModel.Id);
            return RedirectToAction(nameof(Index));
        }
    }
}