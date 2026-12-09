(() => {
    const campo = document.getElementById("Descricao");
    const contador = document.getElementById("contadorDescricao");
    if (campo && contador) {
        const atualizar = () => { contador.textContent = campo.value.length; };
        campo.addEventListener("input", atualizar);
        atualizar();
    }
    
    const modal = document.getElementById("modalExcluir");
    if (modal) {
        document.querySelectorAll("[data-abrir-excluir]").forEach(b => b.addEventListener("click", () => modal.showModal()));
        modal.querySelectorAll("[data-fechar]").forEach(b => b.addEventListener("click", () => modal.close()));
        modal.addEventListener("click", e => { if (e.target === modal) modal.close(); });
    }
})();