using Core;
using Core.Service;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Moq;
using OndeDoarWeb.Controllers;
using OndeDoarWeb.Models;

namespace OndeDoarWebTest.Controllers.Tests;

[TestClass]
public class ManterAvaliacaoAdminControllerTests
{
    private Mock<IAvaliacaoService> avaliacaoServiceMock = null!;
    private Mock<IDoadorService> doadorServiceMock = null!;
    private Mock<IInstituicaoService> instituicaoServiceMock = null!;
    private ManterAvaliacaoAdminController controller = null!;

    [TestInitialize]
    public void Inicializar()
    {
        avaliacaoServiceMock = new Mock<IAvaliacaoService>();
        doadorServiceMock = new Mock<IDoadorService>();
        instituicaoServiceMock = new Mock<IInstituicaoService>();

        var avaliacoes = ObterAvaliacoesDeTeste();

        avaliacaoServiceMock
            .Setup(service => service.GetAll())
            .Returns(avaliacoes);

        foreach (var avaliacao in avaliacoes)
        {
            avaliacaoServiceMock
                .Setup(service => service.Get(avaliacao.Id))
                .Returns(avaliacao);
        }

        avaliacaoServiceMock
            .Setup(service => service.Get(999))
            .Returns((Avaliacao?)null);

        doadorServiceMock
            .Setup(service => service.ObterTodos())
            .Returns(ObterDoadoresDeTeste());

        instituicaoServiceMock
            .Setup(service => service.GetAll())
            .Returns(ObterInstituicoesDeTeste());

        controller = new ManterAvaliacaoAdminController(
            avaliacaoServiceMock.Object,
            doadorServiceMock.Object,
            instituicaoServiceMock.Object);

        controller.TempData = new TempDataDictionary(
            new DefaultHttpContext(),
            Mock.Of<ITempDataProvider>());
    }

    // ---------- Dados de teste ----------
    // Id 1: nota 5, 01/12/2026, Maria Silva / Lar Irmã Dulce
    // Id 2: nota 3, 05/12/2026, João Souza / Casa de Apoio Esperança
    // Id 3: nota 1, 08/12/2026, Maria Silva / Casa de Apoio Esperança
    // Id 4: nota 4, 20/11/2026, doador e instituição que não existem (99)

    private static List<Avaliacao> ObterAvaliacoesDeTeste()
    {
        return
        [
            new Avaliacao { Id = 1, Nota = 5f, Comentario = "Atendimento excelente", Data = new DateTime(2026, 12, 1), IdDoador = 1, IdInstituicao = 1 },
            new Avaliacao { Id = 2, Nota = 3f, Comentario = "Demora na entrega", Data = new DateTime(2026, 12, 5), IdDoador = 2, IdInstituicao = 2 },
            new Avaliacao { Id = 3, Nota = 1f, Comentario = "Conteúdo ofensivo e irrelevante", Data = new DateTime(2026, 12, 8), IdDoador = 1, IdInstituicao = 2 },
            new Avaliacao { Id = 4, Nota = 4f, Comentario = null, Data = new DateTime(2026, 11, 20), IdDoador = 99, IdInstituicao = 99 }
        ];
    }

    private static List<Doador> ObterDoadoresDeTeste()
    {
        return
        [
            new Doador { Id = 1, Nome = "Maria Silva", Email = "maria@teste.com", Telefone = "79999990001" },
            new Doador { Id = 2, Nome = "João Souza", Email = "joao@teste.com", Telefone = "79999990002" }
        ];
    }

    private static List<Instituicao> ObterInstituicoesDeTeste()
    {
        return
        [
            new Instituicao { Id = 1, NomeFantasia = "Lar Irmã Dulce" },
            new Instituicao { Id = 2, NomeFantasia = "Casa de Apoio Esperança" }
        ];
    }

    // ---------- Auxiliares ----------

    private static ManterAvaliacaoAdminViewModel ObterModelo(ActionResult resultado)
    {
        var viewResult = Assert.IsInstanceOfType<ViewResult>(resultado);
        return Assert.IsInstanceOfType<ManterAvaliacaoAdminViewModel>(viewResult.Model);
    }

    private static int[] Ids(ManterAvaliacaoAdminViewModel modelo)
    {
        return modelo.Itens.Select(item => item.Id).ToArray();
    }

    // ---------- Listagem ----------

    [TestMethod]
    public void Index_SemFiltros_DeveRetornarTodasAsAvaliacoes()
    {
        var modelo = ObterModelo(controller.Index(null, null, null));

        Assert.HasCount(4, modelo.Itens);
        Assert.AreEqual(ManterAvaliacaoAdminViewModel.FaixaTodas, modelo.Faixa);
        Assert.AreEqual(ManterAvaliacaoAdminViewModel.OrdemRecentes, modelo.Ordem);
        Assert.IsNull(modelo.Busca);

        avaliacaoServiceMock.Verify(service => service.GetAll(), Times.Once);
    }

    [TestMethod]
    public void Index_DeveMontarNomesDeDoadorEInstituicao()
    {
        var modelo = ObterModelo(controller.Index(null, null, null));

        var item = modelo.Itens.First(i => i.Id == 1);

        Assert.AreEqual("Maria Silva", item.NomeDoador);
        Assert.AreEqual("Lar Irmã Dulce", item.NomeInstituicao);
        Assert.AreEqual(5f, item.Nota);
        Assert.AreEqual("Atendimento excelente", item.Comentario);
    }

    [TestMethod]
    public void Index_QuandoDoadorEInstituicaoNaoExistem_DeveUsarValoresPadrao()
    {
        var modelo = ObterModelo(controller.Index(null, null, null));

        var item = modelo.Itens.First(i => i.Id == 4);

        Assert.AreEqual(ManterAvaliacaoAdminViewModel.DoadorAnonimo, item.NomeDoador);
        Assert.AreEqual("Instituição #99", item.NomeInstituicao);
    }

    [TestMethod]
    public void Index_SemAvaliacoes_DeveRetornarListaVaziaENotaMediaZero()
    {
        avaliacaoServiceMock
            .Setup(service => service.GetAll())
            .Returns(Array.Empty<Avaliacao>());

        var modelo = ObterModelo(controller.Index(null, null, null));

        Assert.HasCount(0, modelo.Itens);
        Assert.AreEqual(0, modelo.TotalPublicadas);
        Assert.AreEqual(0f, modelo.NotaMedia);
        Assert.AreEqual(0, modelo.TotalNotasBaixas);
    }

    [TestMethod]
    public void Index_DeveCalcularIndicadoresSobreTodasAsAvaliacoes()
    {
        var modelo = ObterModelo(controller.Index(null, null, null));

        Assert.AreEqual(4, modelo.TotalPublicadas);
        Assert.AreEqual(3.25f, modelo.NotaMedia, 0.001f);
        Assert.AreEqual(1, modelo.TotalNotasBaixas);
    }

    // ---------- Filtros por faixa de nota ----------

    [TestMethod]
    public void Index_FaixaBaixas_DeveRetornarApenasNotasAteDois()
    {
        var modelo = ObterModelo(controller.Index(null, ManterAvaliacaoAdminViewModel.FaixaBaixas, null));

        CollectionAssert.AreEqual(new[] { 3 }, Ids(modelo));
        Assert.AreEqual(ManterAvaliacaoAdminViewModel.FaixaBaixas, modelo.Faixa);
    }

    [TestMethod]
    public void Index_FaixaMedias_DeveRetornarNotasAcimaDeDoisEAbaixoDeQuatro()
    {
        var modelo = ObterModelo(controller.Index(null, ManterAvaliacaoAdminViewModel.FaixaMedias, null));

        CollectionAssert.AreEqual(new[] { 2 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_FaixaAltas_DeveRetornarNotasDeQuatroOuMais()
    {
        var modelo = ObterModelo(controller.Index(null, ManterAvaliacaoAdminViewModel.FaixaAltas, null));

        CollectionAssert.AreEqual(new[] { 1, 4 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_FaixaInvalida_DeveVoltarParaTodas()
    {
        var modelo = ObterModelo(controller.Index(null, "banana", null));

        Assert.AreEqual(ManterAvaliacaoAdminViewModel.FaixaTodas, modelo.Faixa);
        Assert.HasCount(4, modelo.Itens);
    }

    [TestMethod]
    public void Index_ComFiltro_NaoDeveAlterarOsIndicadores()
    {
        var modelo = ObterModelo(controller.Index(null, ManterAvaliacaoAdminViewModel.FaixaAltas, null));

        Assert.HasCount(2, modelo.Itens);
        Assert.AreEqual(4, modelo.TotalPublicadas);
        Assert.AreEqual(3.25f, modelo.NotaMedia, 0.001f);
        Assert.AreEqual(1, modelo.TotalNotasBaixas);
    }

    // ---------- Pesquisa ----------

    [TestMethod]
    public void Index_BuscaPorComentario_DeveRetornarAvaliacaoCorrespondente()
    {
        var modelo = ObterModelo(controller.Index("excelente", null, null));

        CollectionAssert.AreEqual(new[] { 1 }, Ids(modelo));
        Assert.AreEqual("excelente", modelo.Busca);
    }

    [TestMethod]
    public void Index_BuscaPorDoador_DeveIgnorarMaiusculasEAcentos()
    {
        var modelo = ObterModelo(controller.Index("JOAO", null, null));

        CollectionAssert.AreEqual(new[] { 2 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_BuscaPorInstituicao_DeveIgnorarAcentos()
    {
        var modelo = ObterModelo(controller.Index("irma dulce", null, null));

        CollectionAssert.AreEqual(new[] { 1 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_BuscaSemResultado_DeveRetornarListaVazia()
    {
        var modelo = ObterModelo(controller.Index("texto que não existe", null, null));

        Assert.HasCount(0, modelo.Itens);
    }

    [TestMethod]
    public void Index_BuscaEmBranco_DeveSerIgnorada()
    {
        var modelo = ObterModelo(controller.Index("   ", null, null));

        Assert.IsNull(modelo.Busca);
        Assert.HasCount(4, modelo.Itens);
    }

    [TestMethod]
    public void Index_BuscaComEspacosNasPontas_DeveRemoverOsEspacos()
    {
        var modelo = ObterModelo(controller.Index("  excelente  ", null, null));

        Assert.AreEqual("excelente", modelo.Busca);
        CollectionAssert.AreEqual(new[] { 1 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_BuscaEFaixaJuntas_DeveAplicarOsDoisFiltros()
    {
        // "esperanca" aparece nas avaliações 2 e 3; só a 3 tem nota baixa.
        var modelo = ObterModelo(controller.Index("esperanca", ManterAvaliacaoAdminViewModel.FaixaBaixas, null));

        CollectionAssert.AreEqual(new[] { 3 }, Ids(modelo));
    }

    // ---------- Ordenação ----------

    [TestMethod]
    public void Index_OrdemRecentes_DeveOrdenarDaMaisNovaParaAMaisAntiga()
    {
        var modelo = ObterModelo(controller.Index(null, null, ManterAvaliacaoAdminViewModel.OrdemRecentes));

        CollectionAssert.AreEqual(new[] { 3, 2, 1, 4 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_OrdemAntigas_DeveOrdenarDaMaisAntigaParaAMaisNova()
    {
        var modelo = ObterModelo(controller.Index(null, null, ManterAvaliacaoAdminViewModel.OrdemAntigas));

        CollectionAssert.AreEqual(new[] { 4, 1, 2, 3 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_OrdemMaiorNota_DeveOrdenarDaMaiorParaAMenorNota()
    {
        var modelo = ObterModelo(controller.Index(null, null, ManterAvaliacaoAdminViewModel.OrdemMaiorNota));

        CollectionAssert.AreEqual(new[] { 1, 4, 2, 3 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_OrdemMenorNota_DeveOrdenarDaMenorParaAMaiorNota()
    {
        var modelo = ObterModelo(controller.Index(null, null, ManterAvaliacaoAdminViewModel.OrdemMenorNota));

        CollectionAssert.AreEqual(new[] { 3, 2, 4, 1 }, Ids(modelo));
    }

    [TestMethod]
    public void Index_OrdemInvalida_DeveVoltarParaRecentes()
    {
        var modelo = ObterModelo(controller.Index(null, null, "banana"));

        Assert.AreEqual(ManterAvaliacaoAdminViewModel.OrdemRecentes, modelo.Ordem);
        CollectionAssert.AreEqual(new[] { 3, 2, 1, 4 }, Ids(modelo));
    }

    // ---------- Exclusão individual ----------

    [TestMethod]
    public void Excluir_QuandoAvaliacaoExiste_DeveExcluirEAvisarSucesso()
    {
        var resultado = controller.Excluir(1, "excelente", "altas", "maior");

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);
        Assert.AreEqual("excelente", redirect.RouteValues!["busca"]);
        Assert.AreEqual("altas", redirect.RouteValues["faixa"]);
        Assert.AreEqual("maior", redirect.RouteValues["ordem"]);

        Assert.AreEqual("Avaliação excluída com sucesso.", controller.TempData["Sucesso"]);
        Assert.IsNull(controller.TempData["Erro"]);

        avaliacaoServiceMock.Verify(service => service.Delete(1), Times.Once);
    }

    [TestMethod]
    public void Excluir_QuandoAvaliacaoNaoExiste_NaoDeveExcluirEDeveAvisarErro()
    {
        var resultado = controller.Excluir(999, null, null, null);

        Assert.IsInstanceOfType<RedirectToActionResult>(resultado);

        Assert.IsNotNull(controller.TempData["Erro"]);
        Assert.IsNull(controller.TempData["Sucesso"]);

        avaliacaoServiceMock.Verify(service => service.Delete(It.IsAny<int>()), Times.Never);
    }

    // ---------- Exclusão em lote ----------

    [TestMethod]
    public void ExcluirSelecionadas_SemIds_DeveAvisarErroENaoExcluir()
    {
        var resultado = controller.ExcluirSelecionadas(null, null, null, null);

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);

        Assert.AreEqual("Selecione ao menos uma avaliação para excluir.", controller.TempData["Erro"]);
        avaliacaoServiceMock.Verify(service => service.Delete(It.IsAny<int>()), Times.Never);
    }

    [TestMethod]
    public void ExcluirSelecionadas_ComListaVazia_DeveAvisarErroENaoExcluir()
    {
        controller.ExcluirSelecionadas(Array.Empty<int>(), null, null, null);

        Assert.IsNotNull(controller.TempData["Erro"]);
        avaliacaoServiceMock.Verify(service => service.Delete(It.IsAny<int>()), Times.Never);
    }

    [TestMethod]
    public void ExcluirSelecionadas_ComVariosIds_DeveExcluirTodasEInformarQuantidade()
    {
        controller.ExcluirSelecionadas(new[] { 1, 2 }, null, null, null);

        avaliacaoServiceMock.Verify(service => service.Delete(1), Times.Once);
        avaliacaoServiceMock.Verify(service => service.Delete(2), Times.Once);
        Assert.AreEqual("2 avaliações excluídas com sucesso.", controller.TempData["Sucesso"]);
    }

    [TestMethod]
    public void ExcluirSelecionadas_ComUmId_DeveUsarMensagemNoSingular()
    {
        controller.ExcluirSelecionadas(new[] { 3 }, null, null, null);

        avaliacaoServiceMock.Verify(service => service.Delete(3), Times.Once);
        Assert.AreEqual("1 avaliação excluída com sucesso.", controller.TempData["Sucesso"]);
    }

    [TestMethod]
    public void ExcluirSelecionadas_ComIdsRepetidos_DeveExcluirCadaAvaliacaoUmaVez()
    {
        controller.ExcluirSelecionadas(new[] { 1, 1, 2 }, null, null, null);

        avaliacaoServiceMock.Verify(service => service.Delete(1), Times.Once);
        avaliacaoServiceMock.Verify(service => service.Delete(2), Times.Once);
        Assert.AreEqual("2 avaliações excluídas com sucesso.", controller.TempData["Sucesso"]);
    }

    [TestMethod]
    public void ExcluirSelecionadas_ComIdInexistente_DeveIgnorarEExcluirAsDemais()
    {
        controller.ExcluirSelecionadas(new[] { 1, 999 }, null, null, null);

        avaliacaoServiceMock.Verify(service => service.Delete(1), Times.Once);
        avaliacaoServiceMock.Verify(service => service.Delete(999), Times.Never);
        Assert.AreEqual("1 avaliação excluída com sucesso.", controller.TempData["Sucesso"]);
    }

    [TestMethod]
    public void ExcluirSelecionadas_DeveManterBuscaFaixaEOrdemNoRedirecionamento()
    {
        var resultado = controller.ExcluirSelecionadas(new[] { 1 }, "irma", "altas", "antigas");

        var redirect = Assert.IsInstanceOfType<RedirectToActionResult>(resultado);
        Assert.AreEqual("Index", redirect.ActionName);
        Assert.AreEqual("irma", redirect.RouteValues!["busca"]);
        Assert.AreEqual("altas", redirect.RouteValues["faixa"]);
        Assert.AreEqual("antigas", redirect.RouteValues["ordem"]);
    }
}