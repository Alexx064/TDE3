using System.Globalization;
using GestaoComercialApp.Models;
using GestaoComercialApp.Services;

namespace GestaoComercialApp.Views;

/// <summary>
/// Página de Cadastro de Produtos (CRUD completo da tabela "Produto").
/// Realiza validações de back-end antes de qualquer acesso ao banco SQLite.
/// </summary>
public partial class ProdutosPage : ContentPage
{
    private readonly DatabaseService _databaseService;

    // Guarda o produto selecionado na lista para edição ou exclusão
    private Produto? _produtoSelecionado;

    public ProdutosPage(DatabaseService databaseService)
    {
        InitializeComponent();
        _databaseService = databaseService;
    }

    /// <summary>
    /// Ao abrir a página, carrega todos os produtos cadastrados no SQLite.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarProdutosAsync();
    }

    /// <summary>
    /// Operação READ: Lista todos os produtos na CollectionView.
    /// </summary>
    private async Task CarregarProdutosAsync()
    {
        var produtos = await _databaseService.GetProdutosAsync();
        CvProdutos.ItemsSource = produtos;
        LblTotalProdutos.Text = $"{produtos.Count} registro(s)";
    }

    // =========================================================================
    // REQUISITO 2: VALIDAÇÃO DOS DADOS NO BACK-END ANTES DE ACESSAR O BANCO
    // =========================================================================

    /// <summary>
    /// Valida os campos do produto conforme o Modelo Lógico:
    /// - NomeProduto: obrigatório, NVARCHAR(50)
    /// - Tipo: obrigatório, NVARCHAR(50)
    /// - Preço: obrigatório, MONEY (> 0)
    /// - QtdEstoque: obrigatório, INT (>= 0)
    /// </summary>
    private async Task<Produto?> ObterProdutoValidadoAsync()
    {
        string nomeProduto = TxtNomeProduto.Text?.Trim() ?? string.Empty;
        string tipo = TxtTipo.Text?.Trim() ?? string.Empty;
        string precoTexto = TxtPreco.Text?.Trim()?.Replace(',', '.') ?? string.Empty;
        string estoqueTexto = TxtQtdEstoque.Text?.Trim() ?? string.Empty;

        // 1. Validação do Nome do Produto (NVARCHAR(50))
        if (string.IsNullOrWhiteSpace(nomeProduto))
        {
            await DisplayAlertAsync("Validação", "O campo 'Nome do Produto' é obrigatório.", "OK");
            return null;
        }
        if (nomeProduto.Length > 50)
        {
            await DisplayAlertAsync("Validação", "O 'Nome do Produto' deve ter no máximo 50 caracteres.", "OK");
            return null;
        }

        // 2. Validação do Tipo (NVARCHAR(50))
        if (string.IsNullOrWhiteSpace(tipo))
        {
            await DisplayAlertAsync("Validação", "O campo 'Tipo' é obrigatório.", "OK");
            return null;
        }
        if (tipo.Length > 50)
        {
            await DisplayAlertAsync("Validação", "O 'Tipo' deve ter no máximo 50 caracteres.", "OK");
            return null;
        }

        // 3. Validação do Preço (MONEY > 0)
        if (!decimal.TryParse(precoTexto, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal preco) || preco <= 0)
        {
            await DisplayAlertAsync("Validação", "Informe um 'Preço' válido e maior que zero.", "OK");
            return null;
        }

        // 4. Validação da Quantidade em Estoque (INT >= 0)
        if (!int.TryParse(estoqueTexto, out int qtdEstoque) || qtdEstoque < 0)
        {
            await DisplayAlertAsync("Validação", "Informe uma 'Quantidade em Estoque' inteira válida (zero ou maior).", "OK");
            return null;
        }

        return new Produto
        {
            CodigoProduto = _produtoSelecionado?.CodigoProduto ?? 0,
            NomeProduto = nomeProduto,
            Tipo = tipo,
            Preco = Math.Round(preco, 2),
            QtdEstoque = qtdEstoque
        };
    }

    // =========================================================================
    // REQUISITO 3: OPERAÇÕES DE CRUD (CREATE, UPDATE, DELETE)
    // =========================================================================

    /// <summary>
    /// Operação CREATE / UPDATE: Salva ou atualiza o produto após validar no back-end.
    /// </summary>
    private async void OnSalvarClicked(object? sender, EventArgs e)
    {
        Produto? produto = await ObterProdutoValidadoAsync();
        if (produto is null)
            return;

        try
        {
            bool novoCadastro = produto.CodigoProduto == 0;
            await _databaseService.SaveProdutoAsync(produto);

            await DisplayAlertAsync(
                "Sucesso",
                novoCadastro ? "Produto cadastrado com sucesso!" : "Produto atualizado com sucesso!",
                "OK");

            LimparFormulario();
            await CarregarProdutosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Salvar", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Operação DELETE: Exclui o produto selecionado do banco SQLite.
    /// </summary>
    private async void OnExcluirClicked(object? sender, EventArgs e)
    {
        if (_produtoSelecionado is null)
        {
            await DisplayAlertAsync("Atenção", "Selecione um produto na lista para excluir.", "OK");
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Confirmar Exclusão",
            $"Deseja realmente excluir o produto '{_produtoSelecionado.NomeProduto}'?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await _databaseService.DeleteProdutoAsync(_produtoSelecionado);
            await DisplayAlertAsync("Sucesso", "Produto excluído com sucesso!", "OK");

            LimparFormulario();
            await CarregarProdutosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Excluir", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Preenche os campos da tela ao tocar em um produto na listagem.
    /// </summary>
    private void OnProdutoSelecionado(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Produto produto)
        {
            _produtoSelecionado = produto;
            LblTituloFormulario.Text = "Editar Produto";
            LblCodigoProduto.Text = $"Código do Produto: #{produto.CodigoProduto}";
            TxtNomeProduto.Text = produto.NomeProduto;
            TxtTipo.Text = produto.Tipo;
            TxtPreco.Text = produto.Preco.ToString("F2");
            TxtQtdEstoque.Text = produto.QtdEstoque.ToString();
            BtnSalvar.Text = "Atualizar";
            BtnExcluir.IsEnabled = true;
        }
    }

    private void OnLimparClicked(object? sender, EventArgs e)
    {
        LimparFormulario();
    }

    private void LimparFormulario()
    {
        _produtoSelecionado = null;
        CvProdutos.SelectedItem = null;
        LblTituloFormulario.Text = "Novo Produto";
        LblCodigoProduto.Text = "Código: (Automático)";
        TxtNomeProduto.Text = string.Empty;
        TxtTipo.Text = string.Empty;
        TxtPreco.Text = string.Empty;
        TxtQtdEstoque.Text = string.Empty;
        BtnSalvar.Text = "Salvar";
        BtnExcluir.IsEnabled = false;
    }
}
