using Core;
using Core.Service;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Metadata.Ecma335;

namespace Service
{
    public class PostagemService : IPostagemService
    {
        private const int TamanhoMaximoTitulo = 50;
        private const int TamanhoMaximoDescricao = 250;
        private const string MensagemFalhaAoSalvar =
            "Não foi possível salvar a postagem. Verifique se a instituição informada existe e se os dados respeitam os tamanhos máximos.";

        private readonly OndeDoarContext context;

        public PostagemService(OndeDoarContext context)
        {
            this.context = context;
        }

        /// <summary>
        /// Cria uma nova postagem no banco de dados e retorna o id da postagem criada.
        /// </summary>
        /// <param name="postagem">A postagem a ser criada.</param>
        /// <returns>O id da postagem criada.</returns>
        /// <exception cref="ServiceException">Se os dados forem inválidos ou não puderem ser gravados.</exception>
        public uint Create(Postagem postagem)
        {
            Validar(postagem);

            try
            {
                context.Add(postagem);
                context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                throw new ServiceException(MensagemFalhaAoSalvar, ex);
            }

            return postagem.Id;
        }

        /// <summary>
        /// Exclui a postagem com o id fornecido. Se não existir, nenhuma ação é realizada.
        /// </summary>
        /// <param name="id">O id da postagem a ser excluída.</param>
        public void Delete(uint id)
        {
            var postagem = context.Postagems.Find(id);
            if (postagem != null)
            {
                context.Remove(postagem);
                context.SaveChanges();
            }
        }

        /// <summary>
        /// Atualiza uma postagem existente.
        /// </summary>
        /// <param name="postagem">A postagem a ser atualizada.</param>
        /// <exception cref="ServiceException">Se os dados forem inválidos, a postagem não existir ou não puder ser gravada.</exception>
        public void Edit(Postagem postagem)
        {
            Validar(postagem);

            bool existe = context.Postagems
                .AsNoTracking()
                .Any(p => p.Id == postagem.Id);

            if (!existe)
                throw new ServiceException("Postagem não encontrada.");

            try
            {
                context.Update(postagem);
                context.SaveChanges();
            }
            catch (DbUpdateException ex)
            {
                throw new ServiceException(MensagemFalhaAoSalvar, ex);
            }
        }

        /// <summary>
        /// Obtém uma postagem pelo id (sem rastreamento).
        /// </summary>
        /// <param name="id">O id da postagem.</param>
        /// <returns>A postagem encontrada ou nulo, se ela não existir.</returns>
        public Postagem? Get(uint id)
        {
            return context.Postagems.AsNoTracking().FirstOrDefault(p => p.Id == id);
        }

        /// <summary>
        /// Recupera todas as postagens, das mais recentes para as mais antigas.
        /// </summary>
        /// <returns>Uma coleção de postagens.</returns>
        public IEnumerable<Postagem> GetAll()
        {
            return context.Postagems
                .AsNoTracking()
                .OrderByDescending(p => p.Data)
                .ThenByDescending(p => p.Id)
                .ToList();
        }

        /// <summary>
        /// Busca postagens cujo título começa com o texto informado.
        /// Texto nulo ou vazio retorna todas as postagens.
        /// </summary>
        /// <param name="titulo">Início do título.</param>
        /// <returns>Uma coleção de postagens.</returns>
        public IEnumerable<Postagem> GetByTitulo(string titulo)
        {
            if (string.IsNullOrWhiteSpace(titulo))
                return GetAll();

            var termo = titulo.Trim();

            return context.Postagems
                .AsNoTracking()
                .Where(p => p.Titulo.StartsWith(termo))
                .OrderByDescending(p => p.Data)
                .ThenByDescending(p => p.Id)
                .ToList();
        }

        private static void Validar(Postagem postagem)
        {
            ArgumentNullException.ThrowIfNull(postagem);

            if (string.IsNullOrWhiteSpace(postagem.Titulo))
                throw new ServiceException("O título da postagem é obrigatório.");

            if (postagem.Titulo.Length > TamanhoMaximoTitulo)
                throw new ServiceException($"O título da postagem deve ter no máximo {TamanhoMaximoTitulo} caracteres.");

            if (string.IsNullOrWhiteSpace(postagem.Descricao))
                throw new ServiceException("A descrição da postagem é obrigatória.");

            if (postagem.Descricao.Length > TamanhoMaximoDescricao)
                throw new ServiceException($"A descrição da postagem deve ter no máximo {TamanhoMaximoDescricao} caracteres.");

            if (postagem.InstituicaoId <= 0)
                throw new ServiceException("A instituição da postagem deve ser informada.");

            if (postagem.Data == default)
                throw new ServiceException("A data da postagem é obrigatória.");
        }
    }
}