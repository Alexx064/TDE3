using GestaoComercialApp.Models;
using GestaoComercialApp.Services;

namespace GestaoComercialApp.Views;

/// <summary>
/// Página de Cadastro de Clientes (CRUD completo da tabela "Cliente").
/// Realiza validações de back-end antes de qualquer acesso ao banco SQLite.
/// </summary>
public partial class ClientesPage : ContentPage
{
    private readonly DatabaseService _databaseService;

    // Guarda o cliente selecionado na lista quando o usuário está editando ou excluindo
    private Cliente? _clienteSelecionado;

    public ClientesPage(DatabaseService databaseService)
    {
        InitializeComponent();
        _databaseService = databaseService;
    }

    /// <summary>
    /// Sempre que a página é exibida, recarrega a lista de clientes do banco de dados.
    /// </summary>
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CarregarClientesAsync();
    }

    /// <summary>
    /// Operação READ: Busca todos os clientes no SQLite e exibe na CollectionView.
    /// </summary>
    private async Task CarregarClientesAsync()
    {
        var clientes = await _databaseService.GetClientesAsync();
        CvClientes.ItemsSource = clientes;
        LblTotalClientes.Text = $"{clientes.Count} registro(s)";
    }

    // =========================================================================
    // REQUISITO 2: VALIDAÇÃO DOS DADOS NO BACK-END ANTES DE ACESSAR O BANCO
    // =========================================================================

    /// <summary>
    /// Valida os campos Nome, RG e Telefone respeitando os tipos e limites do Modelo Lógico:
    /// - Nome: obrigatório, NVARCHAR(50)
    /// - RG: obrigatório, numérico positivo, INT(10)
    /// - Telefone: obrigatório, NVARCHAR(14)
    /// </summary>
    private async Task<Cliente?> ObterClienteValidadoAsync()
    {
        string nome = TxtNome.Text?.Trim() ?? string.Empty;
        string rgTexto = TxtRG.Text?.Trim() ?? string.Empty;
        string telefone = TxtTelefone.Text?.Trim() ?? string.Empty;

        // 1. Validação do Nome (NVARCHAR(50))
        if (string.IsNullOrWhiteSpace(nome))
        {
            await DisplayAlertAsync("Validação", "O campo 'Nome' é obrigatório.", "OK");
            return null;
        }
        if (nome.Length > 50)
        {
            await DisplayAlertAsync("Validação", "O 'Nome' deve ter no máximo 50 caracteres.", "OK");
            return null;
        }

        // 2. Validação do RG (INT(10))
        if (string.IsNullOrWhiteSpace(rgTexto) || !long.TryParse(rgTexto, out long rg) || rg <= 0 || rgTexto.Length > 10)
        {
            await DisplayAlertAsync("Validação", "O 'RG' deve conter apenas números positivos (até 10 dígitos).", "OK");
            return null;
        }

        // 3. Validação do Telefone (NVARCHAR(14))
        if (string.IsNullOrWhiteSpace(telefone))
        {
            await DisplayAlertAsync("Validação", "O campo 'Telefone' é obrigatório.", "OK");
            return null;
        }
        if (telefone.Length > 14)
        {
            await DisplayAlertAsync("Validação", "O 'Telefone' deve ter no máximo 14 caracteres.", "OK");
            return null;
        }

        // Retorna o objeto Cliente pronto para ser salvo no banco
        return new Cliente
        {
            CodigoCliente = _clienteSelecionado?.CodigoCliente ?? 0,
            Nome = nome,
            RG = rg,
            Telefone = telefone
        };
    }

    // =========================================================================
    // REQUISITO 3: OPERAÇÕES DE CRUD (CREATE, UPDATE, DELETE)
    // =========================================================================

    /// <summary>
    /// Operação CREATE / UPDATE: Valida os dados no back-end e salva o cliente no SQLite.
    /// </summary>
    private async void OnSalvarClicked(object? sender, EventArgs e)
    {
        // Valida os dados antes de acessar o banco de dados
        Cliente? cliente = await ObterClienteValidadoAsync();
        if (cliente is null)
            return;

        try
        {
            bool novoCadastro = cliente.CodigoCliente == 0;
            await _databaseService.SaveClienteAsync(cliente);

            await DisplayAlertAsync(
                "Sucesso",
                novoCadastro ? "Cliente cadastrado com sucesso!" : "Cliente atualizado com sucesso!",
                "OK");

            LimparFormulario();
            await CarregarClientesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Salvar", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Operação DELETE: Exclui o cliente selecionado do banco de dados SQLite.
    /// </summary>
    private async void OnExcluirClicked(object? sender, EventArgs e)
    {
        if (_clienteSelecionado is null)
        {
            await DisplayAlertAsync("Atenção", "Selecione um cliente na lista para excluir.", "OK");
            return;
        }

        bool confirmar = await DisplayAlertAsync(
            "Confirmar Exclusão",
            $"Deseja realmente excluir o cliente '{_clienteSelecionado.Nome}'?",
            "Sim",
            "Não");

        if (!confirmar)
            return;

        try
        {
            await _databaseService.DeleteClienteAsync(_clienteSelecionado);
            await DisplayAlertAsync("Sucesso", "Cliente excluído com sucesso!", "OK");

            LimparFormulario();
            await CarregarClientesAsync();
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync("Erro ao Excluir", ex.Message, "OK");
        }
    }

    /// <summary>
    /// Preenche o formulário quando o usuário toca em um cliente da lista.
    /// </summary>
    private void OnClienteSelecionado(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Cliente cliente)
        {
            _clienteSelecionado = cliente;
            LblTituloFormulario.Text = "Editar Cliente";
            LblCodigoCliente.Text = $"Código do Cliente: #{cliente.CodigoCliente}";
            TxtNome.Text = cliente.Nome;
            TxtRG.Text = cliente.RG.ToString();
            TxtTelefone.Text = cliente.Telefone;
            BtnSalvar.Text = "Atualizar";
            BtnExcluir.IsEnabled = true;
        }
    }

    private void OnLimparClicked(object? sender, EventArgs e)
    {
        LimparFormulario();
    }

    /// <summary>
    /// Limpa os campos da tela e volta para o modo de Novo Cadastro.
    /// </summary>
    private void LimparFormulario()
    {
        _clienteSelecionado = null;
        CvClientes.SelectedItem = null;
        LblTituloFormulario.Text = "Novo Cliente";
        LblCodigoCliente.Text = "Código: (Automático)";
        TxtNome.Text = string.Empty;
        TxtRG.Text = string.Empty;
        TxtTelefone.Text = string.Empty;
        BtnSalvar.Text = "Salvar";
        BtnExcluir.IsEnabled = false;
    }
}
