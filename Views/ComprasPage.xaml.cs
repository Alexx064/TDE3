using GestaoComercialApp.Models;
using GestaoComercialApp.Services;

namespace GestaoComercialApp.Views;

/// <summary>
/// Página de Compra e Itens da Compra.
/// Implementa o CRUD completo das tabelas "Compra" (Seção 1 e 3) e "ItemCompra" (Seção 2),
/// com validações de back-end antes de acessar o banco SQLite.
/// </summary>
public partial class ComprasPage : ContentPage
{
    private readonly DatabaseService _databaseService;

    // Listas carregadas do banco para preencher os Pickers de Cliente e Produto
    private List<Cliente> _clientes = new();
    private List<Produto> _produtos = new();

    // Registro atualmente selecionado na tabela Compra e na tabela ItemCompra
    private Compra? _compraSelecionada;
    private ItemCompra? _itemSelecionado;

    public ComprasPage(DatabaseService databaseService)
    {
        InitializeComponent();
        _databaseService = databaseService;
        DpDataCompra.Date = DateTime.Today;
    }

    /// <summary>
    /// Ao abrir a página, carrega clientes, produtos e histórico de compras do banco SQLite.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RecarregarDadosAsync();
    }

    /// <summary>
    /// Atualiza os Pickers (Clientes e Produtos), a lista de Compras e os Itens da compra selecionada.
    /// </summary>
    private async Task RecarregarDadosAsync()
    {
        int? idClienteAtual = (PckCliente.SelectedItem as Cliente)?.CodigoCliente ?? _compraSelecionada?.CodigoCliente;
        int? idProdutoAtual = (PckProduto.SelectedItem as Produto)?.CodigoProduto ?? _itemSelecionado?.CodigoProduto;
        int? idCompraAtual = _compraSelecionada?.CodigoCompra;

        // Carrega Clientes e Produtos para os Pickers
        _clientes = await _databaseService.GetClientesAsync();
        _produtos = await _databaseService.GetProdutosAsync();

        PckCliente.ItemsSource = _clientes;
        PckProduto.ItemsSource = _produtos;

        // Operação READ da tabela Compra (com relacionamentos Cliente e ItensCompra)
        var compras = await _databaseService.GetComprasAsync();
        CvCompras.ItemsSource = compras;
        LblTotalCompras.Text = $"{compras.Count} compra(s)";

        // Restaura a seleção nos Pickers caso já houvesse algum item selecionado
        if (idClienteAtual.HasValue)
            PckCliente.SelectedItem = _clientes.FirstOrDefault(c => c.CodigoCliente == idClienteAtual.Value);

        if (idProdutoAtual.HasValue)
            PckProduto.SelectedItem = _produtos.FirstOrDefault(p => p.CodigoProduto == idProdutoAtual.Value);

        // Se havia uma compra aberta em edição, recarrega os dados e os itens dela
        if (idCompraAtual.HasValue && idCompraAtual.Value > 0)
        {
            var compraAtualizada = await _databaseService.GetCompraByIdAsync(idCompraAtual.Value);
            if (compraAtualizada is not null)
            {
                await CarregarCompraSelecionadaAsync(compraAtualizada);
            }
        }
    }

    // =========================================================================
    // PARTE A: VALIDAÇÃO BACK-END E CRUD DA TABELA "COMPRA"
    // =========================================================================

    /// <summary>
    /// Valida no back-end os dados da tabela Compra antes de enviar ao banco SQLite:
    /// - CodigoCliente: deve haver um Cliente selecionado
    /// - DataCompra: deve ser uma data válida
    /// </summary>
    private async Task<Compra?> ObterCompraValidadaAsync()
    {
        if (PckCliente.SelectedItem is not Cliente clienteSelecionado || clienteSelecionado.CodigoCliente <= 0)
        {
            await DisplayAlertAsync("Validação da Compra", "Selecione um Cliente para a compra.", "OK");
            return null;
        }

        DateTime dataCompra = DpDataCompra.Date ?? DateTime.Today;
        if (dataCompra == default)
        {
            await DisplayAlertAsync("Validação da Compra", "Informe uma data válida para a compra.", "OK");
            return null;
        }

        return new Compra
        {
            CodigoCompra = _compraSelecionada?.CodigoCompra ?? 0,
            CodigoCliente = clienteSelecionado.CodigoCliente,
            DataCompra = dataCompra,
            ValorTotal = _compraSelecionada?.ValorTotal ?? 0m
        };
    }

    /// <summary>
    /// Operação CREATE / UPDATE da tabela Compra.
    /// </summary>
    private async void OnSalvarCompraClicked(object? sender, EventArgs e)
    {
        Compra? compra = await ObterCompraValidadaAsync();
        if (compra is null)
            return;

        try
        {
            bool novaCompra = compra.CodigoCompra == 0;
            int idCompra = await _databaseService.SaveCompraAsync(compra);
            var compraSalva = await _databaseService.GetCompraByIdAsync(idCompra);

            await DisplayAlertAsync(
                "Sucesso",
                novaCompra
                    ? $"Compra #{idCompra} criada! Agora adicione os itens na seção 2 abaixo."
                    : $"Compra #{idCompra} atualizada com sucesso!",
                "OK");

            await RecarregarDadosAsync();
            if (compraSalva is not null)
            {
                await CarregarCompraSelecionadaAsync(compraSalva);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Salvar Compra", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Operação DELETE da tabela Compra (devolve os itens ao estoque e apaga a compra).
    /// </summary>
    private async void OnExcluirCompraClicked(object? sender, EventArgs e)
    {
        if (_compraSelecionada is null)
        {
            await DisplayAlertAsync("Atenção", "Selecione uma compra para excluir.", "OK");
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Confirmar Exclusão",
            $"Deseja excluir a Compra #{_compraSelecionada.CodigoCompra} e devolver seus itens ao estoque?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await _databaseService.DeleteCompraAsync(_compraSelecionada);
            await DisplayAlertAsync("Sucesso", "Compra excluída e estoque atualizado!", "OK");

            LimparFormularioCompra();
            await RecarregarDadosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Excluir Compra", ex.Message, "OK");
        }
    }

    private async void OnCompraSelecionada(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Compra compra)
        {
            await CarregarCompraSelecionadaAsync(compra);
        }
    }

    /// <summary>
    /// Exibe os dados da compra selecionada e carrega todos os seus ItensCompra (Operação READ de ItemCompra).
    /// </summary>
    private async Task CarregarCompraSelecionadaAsync(Compra compra)
    {
        _compraSelecionada = compra;
        LblTituloCompra.Text = $"1. Editando Compra #{compra.CodigoCompra}";
        LblCodigoCompra.Text = $"Código da Compra: #{compra.CodigoCompra}";
        PckCliente.SelectedItem = _clientes.FirstOrDefault(c => c.CodigoCliente == compra.CodigoCliente);
        DpDataCompra.Date = compra.DataCompra;
        BtnSalvarCompra.Text = "Atualizar Compra";
        BtnExcluirCompra.IsEnabled = true;

        // Habilita o painel de Itens da Compra (Tabela ItemCompra)
        PainelFormularioItem.IsEnabled = true;
        LblStatusCompraItens.Text = $"Gerenciando itens da Compra #{compra.CodigoCompra} ({compra.NomeCliente})";

        // Operação READ da tabela ItemCompra
        var itens = await _databaseService.GetItensByCompraAsync(compra.CodigoCompra);
        CvItensCompra.ItemsSource = itens;
        TxtValorTotal.Text = itens.Sum(i => i.ValorParcial).ToString("C2");
    }

    private void OnNovaCompraClicked(object? sender, EventArgs e)
    {
        LimparFormularioCompra();
    }

    private void LimparFormularioCompra()
    {
        _compraSelecionada = null;
        CvCompras.SelectedItem = null;
        LblTituloCompra.Text = "1. Dados da Compra (Tabela Compra)";
        LblCodigoCompra.Text = "Código da Compra: (Nova Compra)";
        PckCliente.SelectedItem = null;
        DpDataCompra.Date = DateTime.Today;
        TxtValorTotal.Text = 0m.ToString("C2");
        BtnSalvarCompra.Text = "Criar Compra";
        BtnExcluirCompra.IsEnabled = false;

        LimparFormularioItem();
        PainelFormularioItem.IsEnabled = false;
        LblStatusCompraItens.Text = "Crie ou selecione uma compra para gerenciar seus itens.";
        CvItensCompra.ItemsSource = null;
    }

    // =========================================================================
    // PARTE B: VALIDAÇÃO BACK-END E CRUD DA TABELA "ITEMCOMPRA"
    // =========================================================================

    /// <summary>
    /// Calcula e exibe em tempo real o Valor Parcial (Preço Unitário x Quantidade) na tela.
    /// </summary>
    private void OnProdutoOuQuantidadeAlterada(object? sender, EventArgs e)
    {
        if (PckProduto.SelectedItem is Produto prod &&
            int.TryParse(TxtQuantidadeItem.Text?.Trim(), out int qtd) &&
            qtd > 0)
        {
            decimal valorParcial = prod.Preco * qtd;
            TxtValorParcial.Text = valorParcial.ToString("C2");
        }
        else
        {
            TxtValorParcial.Text = 0m.ToString("C2");
        }
    }

    /// <summary>
    /// Valida no back-end os dados da tabela ItemCompra antes de salvar no banco SQLite:
    /// - Deve existir uma Compra selecionada (CodigoCompra)
    /// - Deve existir um Produto selecionado (CodigoProduto)
    /// - Quantidade deve ser inteira e maior que zero
    /// </summary>
    private async Task<ItemCompra?> ObterItemCompraValidadoAsync()
    {
        if (_compraSelecionada is null || _compraSelecionada.CodigoCompra <= 0)
        {
            await DisplayAlertAsync("Validação do Item", "Crie ou selecione uma compra antes de adicionar itens.", "OK");
            return null;
        }

        if (PckProduto.SelectedItem is not Produto produtoSelecionado || produtoSelecionado.CodigoProduto <= 0)
        {
            await DisplayAlertAsync("Validação do Item", "Selecione um produto para o item da compra.", "OK");
            return null;
        }

        string qtdTexto = TxtQuantidadeItem.Text?.Trim() ?? string.Empty;
        if (!int.TryParse(qtdTexto, out int quantidade) || quantidade <= 0)
        {
            await DisplayAlertAsync("Validação do Item", "Informe uma quantidade inteira maior que zero.", "OK");
            return null;
        }

        return new ItemCompra
        {
            CodigoItem = _itemSelecionado?.CodigoItem ?? 0,
            CodigoCompra = _compraSelecionada.CodigoCompra,
            CodigoProduto = produtoSelecionado.CodigoProduto,
            Quantidade = quantidade,
            ValorParcial = produtoSelecionado.Preco * quantidade
        };
    }

    /// <summary>
    /// Operação CREATE / UPDATE da tabela ItemCompra.
    /// </summary>
    private async void OnSalvarItemClicked(object? sender, EventArgs e)
    {
        ItemCompra? item = await ObterItemCompraValidadoAsync();
        if (item is null)
            return;

        try
        {
            bool novoItem = item.CodigoItem == 0;
            await _databaseService.SaveItemCompraAsync(item);

            await DisplayAlertAsync(
                "Sucesso",
                novoItem ? "Item adicionado à compra!" : "Item da compra atualizado!",
                "OK");

            LimparFormularioItem();
            await RecarregarDadosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Salvar Item", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Operação DELETE da tabela ItemCompra (remove o item, devolve ao estoque e recalcula ValorTotal).
    /// </summary>
    private async void OnExcluirItemClicked(object? sender, EventArgs e)
    {
        if (_itemSelecionado is null)
        {
            await DisplayAlertAsync("Atenção", "Selecione um item na lista para remover.", "OK");
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Remover Item",
            $"Deseja remover o item '{_itemSelecionado.NomeProduto}' da compra?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await _databaseService.DeleteItemCompraAsync(_itemSelecionado);
            await DisplayAlertAsync("Sucesso", "Item removido e estoque atualizado!", "OK");

            LimparFormularioItem();
            await RecarregarDadosAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Remover Item", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Preenche os campos do item quando o usuário seleciona um ItemCompra na lista.
    /// </summary>
    private void OnItemCompraSelecionado(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is ItemCompra item)
        {
            _itemSelecionado = item;
            LblCodigoItem.Text = $"Editando Item #{item.CodigoItem}";
            PckProduto.SelectedItem = _produtos.FirstOrDefault(p => p.CodigoProduto == item.CodigoProduto);
            TxtQuantidadeItem.Text = item.Quantidade.ToString();
            TxtValorParcial.Text = item.ValorParcial.ToString("C2");
            BtnSalvarItem.Text = "Atualizar Item";
            BtnExcluirItem.IsEnabled = true;
        }
    }

    private void OnLimparItemClicked(object? sender, EventArgs e)
    {
        LimparFormularioItem();
    }

    private void LimparFormularioItem()
    {
        _itemSelecionado = null;
        CvItensCompra.SelectedItem = null;
        LblCodigoItem.Text = "Item: (Novo Item)";
        PckProduto.SelectedItem = null;
        TxtQuantidadeItem.Text = string.Empty;
        TxtValorParcial.Text = 0m.ToString("C2");
        BtnSalvarItem.Text = "Adicionar Item";
        BtnExcluirItem.IsEnabled = false;
    }
}
