using Core;
using Core.Service;
using Microsoft.AspNetCore.Mvc;
using Moq;
using OndeDoarWeb.Controllers;
using OndeDoarWeb.Models;
using Service;

namespace OndeDoarWebTest.Controllers.Tests;

[TestClass]
public class PostagemControllerTests
{
    // Mesmo valor da constante provisória do PostagemController.
    // Quando o login (CSU01) existir, este teste passa a simular a instituição autenticada.
    private const int IdInstituicaoAtual = 1;

    private Mock<IPostagemService> postagemServiceMock = null!;
    private PostagemController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        postagemServiceMock = new Mock<IPostagemService>();

        postagemServiceMock
            .Setup(service => service.GetAll())
            .Returns(ObterPostagensDeTeste());

        postagemServiceMock
            .Setup(service => service.Get(1))
            .Returns(ObterPostagensDeTeste().First(p => p.Id == 1));

        postagemServiceMock
            .Setup(service => service.Get(2))
            .Returns(ObterPostagensDeTeste().First(p => p.Id == 2));

        // Postagem que pertence a outra instituição.
        postagemServiceMock
            .Setup(service => service.Get(3))
            .Returns(ObterPostagensDeTeste().First(p => p.Id == 3));

        postagemServiceMock
            .Setup(service => service.Get(999))
            .Returns((Postagem?)null);

        controller = new PostagemController(postagemServiceMock.Object);
    }

    // ---------- Index ----------

    [TestMethod]
    public void Index_QuandoChamado_DeveRetornarSomentePostagensDaInstituicao()
    {
        var resultado = controller.Index();

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagens = Assert.IsInstanceOfType<IEnumerable<PostagemViewModel>>(viewResult.ViewData.Model).ToList();

        Assert.HasCount(2, postagens);
        CollectionAssert.AreEquivalent(
            new uint[] { 1, 2 },
            postagens.Select(p => p.Id).ToList());
        Assert.AreEqual("Campanha de Alimentos", postagens.First(p => p.Id == 1).Titulo);

        postagemServiceMock.Verify(service => service.GetAll(), Times.Once);
    }

    [TestMethod]
    public void Index_QuandoNaoExistemPostagens_DeveRetornarViewComColecaoVazia()
    {
        postagemServiceMock
            .Setup(service => service.GetAll())
            .Returns(Array.Empty<Postagem>());

        var resultado = controller.Index();

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagens = Assert.IsInstanceOfType<IEnumerable<PostagemViewModel>>(viewResult.ViewData.Model);

        Assert.IsEmpty(postagens);
    }

    // ---------- Details ----------

    [TestMethod]
    public void Details_QuandoPostagemExiste_DeveRetornarViewComPostagem()
    {
        var resultado = controller.Details(1);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagem = Assert.IsInstanceOfType<PostagemViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual(1u, postagem.Id);
        Assert.AreEqual("Campanha de Alimentos", postagem.Titulo);

        postagemServiceMock.Verify(service => service.Get(1), Times.Once);
    }

    [TestMethod]
    public void Details_QuandoPostagemNaoExiste_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Details(999));
    }

    [TestMethod]
    public void Details_QuandoPostagemEDeOutraInstituicao_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Details(3));
    }

    // ---------- Create ----------

    [TestMethod]
    public void Create_QuandoRequisicaoGet_DeveRetornarViewComModeloInicial()
    {
        var resultado = controller.Create();

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagem = Assert.IsInstanceOfType<PostagemViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual(0u, postagem.Id);
        Assert.IsFalse(postagem.Data == default);
        Assert.AreEqual(IdInstituicaoAtual, postagem.InstituicaoId);
    }

    [TestMethod]
    public void Create_QuandoModeloValido_DeveCriarPostagemERedirecionarParaIndex()
    {
        var modelo = CriarModeloDeNovaPostagem();
        Postagem? postagemCriada = null;

        postagemServiceMock
            .Setup(service => service.Create(It.IsAny<Postagem>()))
            .Callback<Postagem>(postagem => postagemCriada = postagem);

        var resultado = controller.Create(modelo);

        VerificarRedirecionamentoParaIndex(resultado);

        Assert.IsNotNull(postagemCriada);
        Assert.AreEqual(modelo.Titulo, postagemCriada.Titulo);
        Assert.AreEqual(modelo.Descricao, postagemCriada.Descricao);
        Assert.AreEqual(modelo.Data, postagemCriada.Data);
        // O controller ignora Id e instituição que vieram do formulário.
        Assert.AreEqual(0u, postagemCriada.Id);
        Assert.AreEqual(IdInstituicaoAtual, postagemCriada.InstituicaoId);

        postagemServiceMock.Verify(service => service.Create(It.IsAny<Postagem>()), Times.Once);
    }

    [TestMethod]
    public void Create_QuandoModeloInvalido_NaoDeveCriarPostagem()
    {
        controller.ModelState.AddModelError(nameof(PostagemViewModel.Titulo), "O campo Título é obrigatório.");

        var resultado = controller.Create(CriarModeloDeNovaPostagem());

        Assert.IsInstanceOfType<ViewResult>(resultado);
        postagemServiceMock.Verify(service => service.Create(It.IsAny<Postagem>()), Times.Never);
    }

    [TestMethod]
    public void Create_QuandoServiceLancaServiceException_DeveRetornarViewComErroNoModelState()
    {
        postagemServiceMock
            .Setup(service => service.Create(It.IsAny<Postagem>()))
            .Throws(new ServiceException("O título da postagem é obrigatório."));

        var resultado = controller.Create(CriarModeloDeNovaPostagem());

        Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.IsFalse(controller.ModelState.IsValid);
        Assert.AreEqual(
            "O título da postagem é obrigatório.",
            controller.ModelState[string.Empty]!.Errors[0].ErrorMessage);
    }

    // ---------- Edit ----------

    [TestMethod]
    public void Edit_QuandoRequisicaoGetEPostagemExiste_DeveRetornarViewComPostagem()
    {
        var resultado = controller.Edit(1);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagem = Assert.IsInstanceOfType<PostagemViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual(1u, postagem.Id);
        Assert.AreEqual("Campanha de Alimentos", postagem.Titulo);

        postagemServiceMock.Verify(service => service.Get(1), Times.Once);
    }

    [TestMethod]
    public void Edit_QuandoRequisicaoGetEPostagemNaoExiste_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Edit(999));
    }

    [TestMethod]
    public void Edit_QuandoRequisicaoGetEPostagemEDeOutraInstituicao_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Edit(3));
    }

    [TestMethod]
    public void Edit_QuandoModeloValido_DeveAtualizarPostagemERedirecionarParaIndex()
    {
        var modelo = CriarModeloDePostagemExistente();
        Postagem? postagemEditada = null;

        postagemServiceMock
            .Setup(service => service.Edit(It.IsAny<Postagem>()))
            .Callback<Postagem>(postagem => postagemEditada = postagem);

        var resultado = controller.Edit(modelo);

        VerificarRedirecionamentoParaIndex(resultado);

        Assert.IsNotNull(postagemEditada);
        Assert.AreEqual(modelo.Id, postagemEditada.Id);
        Assert.AreEqual(modelo.Titulo, postagemEditada.Titulo);
        Assert.AreEqual(IdInstituicaoAtual, postagemEditada.InstituicaoId);

        postagemServiceMock.Verify(service => service.Edit(It.IsAny<Postagem>()), Times.Once);
    }

    [TestMethod]
    public void Edit_QuandoModeloInvalido_NaoDeveAtualizarPostagem()
    {
        controller.ModelState.AddModelError(nameof(PostagemViewModel.Titulo), "O campo Título é obrigatório.");

        var resultado = controller.Edit(CriarModeloDePostagemExistente());

        Assert.IsInstanceOfType<ViewResult>(resultado);
        postagemServiceMock.Verify(service => service.Edit(It.IsAny<Postagem>()), Times.Never);
    }

    [TestMethod]
    public void Edit_QuandoPostagemNaoExiste_DeveRetornarNotFoundENaoAtualizar()
    {
        var modelo = CriarModeloDePostagemExistente();
        modelo.Id = 999;

        var resultado = controller.Edit(modelo);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        postagemServiceMock.Verify(service => service.Edit(It.IsAny<Postagem>()), Times.Never);
    }

    [TestMethod]
    public void Edit_QuandoPostagemEDeOutraInstituicao_DeveRetornarNotFoundENaoAtualizar()
    {
        var modelo = CriarModeloDePostagemExistente();
        modelo.Id = 3;

        var resultado = controller.Edit(modelo);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        postagemServiceMock.Verify(service => service.Edit(It.IsAny<Postagem>()), Times.Never);
    }

    [TestMethod]
    public void Edit_QuandoServiceLancaServiceException_DeveRetornarViewComErroNoModelState()
    {
        postagemServiceMock
            .Setup(service => service.Edit(It.IsAny<Postagem>()))
            .Throws(new ServiceException("Postagem não encontrada."));

        var resultado = controller.Edit(CriarModeloDePostagemExistente());

        Assert.IsInstanceOfType<ViewResult>(resultado);
        Assert.IsFalse(controller.ModelState.IsValid);
    }

    // ---------- Delete ----------

    [TestMethod]
    public void Delete_QuandoRequisicaoGetEPostagemExiste_DeveRetornarViewComPostagem()
    {
        var resultado = controller.Delete(1);

        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        var postagem = Assert.IsInstanceOfType<PostagemViewModel>(viewResult.ViewData.Model);

        Assert.AreEqual(1u, postagem.Id);
        Assert.AreEqual("Campanha de Alimentos", postagem.Titulo);

        postagemServiceMock.Verify(service => service.Get(1), Times.Once);
    }

    [TestMethod]
    public void Delete_QuandoRequisicaoGetEPostagemNaoExiste_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Delete(999));
    }

    [TestMethod]
    public void Delete_QuandoRequisicaoGetEPostagemEDeOutraInstituicao_DeveRetornarNotFound()
    {
        Assert.IsInstanceOfType<NotFoundResult>(controller.Delete(3));
    }

    [TestMethod]
    public void Delete_QuandoRequisicaoPost_DeveExcluirPostagemERedirecionarParaIndex()
    {
        var modelo = CriarModeloDePostagemExistente();

        var resultado = controller.Delete(modelo);

        VerificarRedirecionamentoParaIndex(resultado);
        postagemServiceMock.Verify(service => service.Delete(modelo.Id), Times.Once);
    }

    [TestMethod]
    public void Delete_QuandoRequisicaoPostEPostagemEDeOutraInstituicao_DeveRetornarNotFoundENaoExcluir()
    {
        var modelo = CriarModeloDePostagemExistente();
        modelo.Id = 3;

        var resultado = controller.Delete(modelo);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        postagemServiceMock.Verify(service => service.Delete(It.IsAny<uint>()), Times.Never);
    }

    [TestMethod]
    public void Delete_QuandoRequisicaoPostEPostagemNaoExiste_DeveRetornarNotFoundENaoExcluir()
    {
        var modelo = CriarModeloDePostagemExistente();
        modelo.Id = 999;

        var resultado = controller.Delete(modelo);

        Assert.IsInstanceOfType<NotFoundResult>(resultado);
        postagemServiceMock.Verify(service => service.Delete(It.IsAny<uint>()), Times.Never);
    }

    // ---------- Auxiliares ----------

    private static void VerificarRedirecionamentoParaIndex(ActionResult resultado)
    {
        var redirectResult = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.IsNull(redirectResult.ControllerName);
        Assert.AreEqual(nameof(PostagemController.Index), redirectResult.ActionName);
    }

    private static PostagemViewModel CriarModeloDeNovaPostagem()
    {
        return new PostagemViewModel
        {
            Id = 4,
            Titulo = "Nova Campanha",
            Descricao = "Descrição da nova campanha",
            Data = new DateTime(2026, 11, 9),
            InstituicaoId = 99
        };
    }

    private static PostagemViewModel CriarModeloDePostagemExistente()
    {
        return new PostagemViewModel
        {
            Id = 2,
            Titulo = "Campanha Editada",
            Descricao = "Descrição atualizada",
            Data = new DateTime(2026, 10, 5),
            InstituicaoId = 99
        };
    }

    private static IEnumerable<Postagem> ObterPostagensDeTeste()
    {
        return new List<Postagem>
        {
            new Postagem { Id = 1, Titulo = "Campanha de Alimentos", Descricao = "Arrecadação de alimentos perecíveis", Data = new DateTime(2026, 10, 1), InstituicaoId = 1 },
            new Postagem { Id = 2, Titulo = "Campanha de Roupas", Descricao = "Arrecadação de agasalhos", Data = new DateTime(2026, 10, 5), InstituicaoId = 1 },
            new Postagem { Id = 3, Titulo = "Doação de Livros", Descricao = "Arrecadação de material escolar", Data = new DateTime(2026, 10, 10), InstituicaoId = 2 }
        };
    }
}