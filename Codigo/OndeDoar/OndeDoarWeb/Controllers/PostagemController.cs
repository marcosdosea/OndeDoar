using Core;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using OndeDoarWeb.Mapper;
using OndeDoarWeb.Models;
using Service;

namespace OndeDoarWeb.Controllers
{
    public class PostagemController : Controller
    {
        // Provisório: enquanto o CSU01 (Autenticar Usuário) não existe, usamos uma instituição fixa.
        // Depois, trocar pelo id da instituição autenticada.
        private const int IdInstituicaoProvisorio = 1;

        private readonly IPostagemService postagemService;

        public PostagemController(IPostagemService postagemService)
        {
            this.postagemService = postagemService;
        }

        private int ObterIdInstituicao()
        {
            return IdInstituicaoProvisorio;
        }

        // Retorna a postagem apenas se ela pertencer à instituição atual.
        private Postagem? ObterPostagemDaInstituicao(uint id)
        {
            var postagem = postagemService.Get(id);
            if (postagem == null || postagem.InstituicaoId != ObterIdInstituicao())
                return null;

            return postagem;
        }

        // GET: PostagemController
        public ActionResult Index()
        {
            var postagens = postagemService.GetAll()
                .Where(p => p.InstituicaoId == ObterIdInstituicao());
            return View(PostagemMapper.ToViewModel(postagens));
        }

        // GET: PostagemController/Details/5
        public ActionResult Details(uint id)
        {
            var postagem = ObterPostagemDaInstituicao(id);
            if (postagem == null)
                return NotFound();

            return View(PostagemMapper.ToViewModel(postagem));
        }

        // GET: PostagemController/Create
        public ActionResult Create()
        {
            return View(new PostagemViewModel
            {
                Data = DateTime.Today,
                InstituicaoId = ObterIdInstituicao()
            });
        }

        // POST: PostagemController/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(PostagemViewModel postagemViewModel)
        {
            // Id e instituição nunca vêm do formulário.
            postagemViewModel.Id = 0;
            postagemViewModel.InstituicaoId = ObterIdInstituicao();

            if (ModelState.IsValid)
            {
                try
                {
                    postagemService.Create(PostagemMapper.ToEntity(postagemViewModel));
                    return RedirectToAction(nameof(Index));
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            return View(postagemViewModel);
        }

        // GET: PostagemController/Edit/5
        public ActionResult Edit(uint id)
        {
            var postagem = ObterPostagemDaInstituicao(id);
            if (postagem == null)
                return NotFound();

            return View(PostagemMapper.ToViewModel(postagem));
        }

        // POST: PostagemController/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(PostagemViewModel postagemViewModel)
        {
            if (ObterPostagemDaInstituicao(postagemViewModel.Id) == null)
                return NotFound();

            postagemViewModel.InstituicaoId = ObterIdInstituicao();

            if (ModelState.IsValid)
            {
                try
                {
                    postagemService.Edit(PostagemMapper.ToEntity(postagemViewModel));
                    return RedirectToAction(nameof(Index));
                }
                catch (ServiceException ex)
                {
                    ModelState.AddModelError(string.Empty, ex.Message);
                }
            }
            return View(postagemViewModel);
        }

        // GET: PostagemController/Delete/5
        public ActionResult Delete(uint id)
        {
            var postagem = ObterPostagemDaInstituicao(id);
            if (postagem == null)
                return NotFound();

            return View(PostagemMapper.ToViewModel(postagem));
        }

        // POST: PostagemController/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Delete(PostagemViewModel postagemViewModel)
        {
            if (ObterPostagemDaInstituicao(postagemViewModel.Id) == null)
                return NotFound();

            postagemService.Delete(postagemViewModel.Id);
            return RedirectToAction(nameof(Index));
        }
    }
}