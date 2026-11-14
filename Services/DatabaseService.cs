using SQLite;
using SQLiteNetExtensionsAsync.Extensions;
using GestaoComercialApp.Models;

namespace GestaoComercialApp.Services;

/// <summary>
/// Serviço responsável por gerenciar a conexão com o banco de dados local SQLite
/// e executar o CRUD completo nas 4 tabelas: Cliente, Produto, Compra e ItemCompra.
/// Utiliza os pacotes 'sqlite-net-pcl' e 'SQLiteNetExtensions.Async'.
/// </summary>
public class DatabaseService
{
    // Conexão assíncrona com o banco SQLite
    private SQLiteAsyncConnection? _database;

    // Caminho físico do arquivo .db3 no dispositivo (Android / Windows)
    private readonly string _dbPath;

    public DatabaseService()
    {
        // FileSystem.AppDataDirectory retorna a pasta segura do aplicativo em qualquer plataforma
        _dbPath = Path.Combine(FileSystem.AppDataDirectory, "gestao_comercial.db3");
    }

    /// <summary>
    /// Inicializa a conexão com o SQLite (caso ainda não exista) e cria as 4 tabelas do Modelo Lógico.
    /// </summary>
    private async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        if (_database is not null)
            return _database;

        // Abre ou cria o arquivo do banco de dados SQLite
        _database = new SQLiteAsyncConnection(
            _dbPath,
            SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

        // Ativa o suporte a chaves estrangeiras no SQLite
        await _database.ExecuteAsync("PRAGMA foreign_keys = ON;");

        // Cria as 4 tabelas caso ainda não existam no banco
        await _database.CreateTableAsync<Cliente>();
        await _database.CreateTableAsync<Produto>();
        await _database.CreateTableAsync<Compra>();
        await _database.CreateTableAsync<ItemCompra>();

        return _database;
    }

    // =========================================================================
    // 1. CRUD DA TABELA CLIENTE (Create, Read, Update, Delete)
    // =========================================================================

    /// <summary>
    /// READ: Retorna todos os clientes cadastrados no banco de dados.
    /// </summary>
    public async Task<List<Cliente>> GetClientesAsync()
    {
        var db = await GetConnectionAsync();
        return await db.Table<Cliente>().OrderBy(c => c.Nome).ToListAsync();
    }

    /// <summary>
    /// CREATE / UPDATE: Insere um novo cliente (CodigoCliente == 0) ou atualiza um existente.
    /// </summary>
    public async Task<int> SaveClienteAsync(Cliente cliente)
    {
        var db = await GetConnectionAsync();

        if (cliente.CodigoCliente == 0)
        {
            // CREATE (INSERT)
            return await db.InsertAsync(cliente);
        }
        else
        {
            // UPDATE
            return await db.UpdateAsync(cliente);
        }
    }

    /// <summary>
    /// DELETE: Exclui um cliente do banco de dados (verificando antes se possui compras vinculadas).
    /// </summary>
    public async Task<int> DeleteClienteAsync(Cliente cliente)
    {
        var db = await GetConnectionAsync();

        // Verifica se o cliente possui compras registradas para manter a integridade referencial
        int comprasDoCliente = await db.Table<Compra>()
            .Where(c => c.CodigoCliente == cliente.CodigoCliente)
            .CountAsync();

        if (comprasDoCliente > 0)
        {
            throw new InvalidOperationException(
                "Não é possível excluir este cliente pois ele já possui compras registradas.");
        }

        return await db.DeleteAsync(cliente);
    }

    // =========================================================================
    // 2. CRUD DA TABELA PRODUTO (Create, Read, Update, Delete)
    // =========================================================================

    /// <summary>
    /// READ: Retorna todos os produtos cadastrados no banco de dados.
    /// </summary>
    public async Task<List<Produto>> GetProdutosAsync()
    {
        var db = await GetConnectionAsync();
        return await db.Table<Produto>().OrderBy(p => p.NomeProduto).ToListAsync();
    }

    /// <summary>
    /// CREATE / UPDATE: Insere um novo produto (CodigoProduto == 0) ou atualiza um existente.
    /// </summary>
    public async Task<int> SaveProdutoAsync(Produto produto)
    {
        var db = await GetConnectionAsync();

        if (produto.CodigoProduto == 0)
        {
            // CREATE (INSERT)
            return await db.InsertAsync(produto);
        }
        else
        {
            // UPDATE
            return await db.UpdateAsync(produto);
        }
    }

    /// <summary>
    /// DELETE: Exclui um produto do banco de dados (bloqueando caso já pertença a algum ItemCompra).
    /// </summary>
    public async Task<int> DeleteProdutoAsync(Produto produto)
    {
        var db = await GetConnectionAsync();

        int itensVinculados = await db.Table<ItemCompra>()
            .Where(i => i.CodigoProduto == produto.CodigoProduto)
            .CountAsync();

        if (itensVinculados > 0)
        {
            throw new InvalidOperationException(
                "Não é possível excluir este produto pois ele já está vinculado a itens de compra.");
        }

        return await db.DeleteAsync(produto);
    }

    // =========================================================================
    // 3. CRUD DA TABELA COMPRA (Create, Read, Update, Delete)
    // =========================================================================

    /// <summary>
    /// READ: Retorna todas as compras carregando seus relacionamentos (Cliente e ItensCompra)
    /// por meio do método GetAllWithChildrenAsync do pacote SQLiteNetExtensions.Async.
    /// </summary>
    public async Task<List<Compra>> GetComprasAsync()
    {
        var db = await GetConnectionAsync();
        var compras = await db.GetAllWithChildrenAsync<Compra>(recursive: true);
        return compras.OrderByDescending(c => c.CodigoCompra).ToList();
    }

    /// <summary>
    /// READ POR ID: Busca uma compra específica com seu Cliente e seus ItensCompra carregados.
    /// </summary>
    public async Task<Compra?> GetCompraByIdAsync(int codigoCompra)
    {
        var db = await GetConnectionAsync();
        return await db.FindWithChildrenAsync<Compra>(codigoCompra, recursive: true);
    }

    /// <summary>
    /// CREATE / UPDATE: Cria uma nova compra ou atualiza o cliente/data de uma compra existente.
    /// </summary>
    public async Task<int> SaveCompraAsync(Compra compra)
    {
        var db = await GetConnectionAsync();

        if (compra.CodigoCompra == 0)
        {
            // CREATE (INSERT)
            await db.InsertAsync(compra);
        }
        else
        {
            // UPDATE: Recalcula o ValorTotal com base nos itens antes de atualizar
            await RecalcularValorTotalCompraAsync(compra.CodigoCompra);
            var itens = await db.Table<ItemCompra>()
                .Where(i => i.CodigoCompra == compra.CodigoCompra)
                .ToListAsync();

            compra.ValorTotal = itens.Sum(i => i.ValorParcial);
            await db.UpdateAsync(compra);
        }

        return compra.CodigoCompra;
    }

    /// <summary>
    /// DELETE: Exclui uma compra e todos os seus itens, devolvendo as quantidades ao estoque dos produtos.
    /// </summary>
    public async Task DeleteCompraAsync(Compra compra)
    {
        var db = await GetConnectionAsync();

        // Busca todos os itens vinculados a esta compra
        var itens = await db.Table<ItemCompra>()
            .Where(i => i.CodigoCompra == compra.CodigoCompra)
            .ToListAsync();

        // Devolve a quantidade de cada item para o estoque do respectivo produto
        foreach (var item in itens)
        {
            var produto = await db.FindAsync<Produto>(item.CodigoProduto);
            if (produto is not null)
            {
                produto.QtdEstoque += item.Quantidade;
                await db.UpdateAsync(produto);
            }
            await db.DeleteAsync(item);
        }

        // Por fim, exclui o registro da compra
        await db.DeleteAsync(compra);
    }

    /// <summary>
    /// Soma o ValorParcial de todos os itens da compra e atualiza o campo ValorTotal na tabela Compra.
    /// </summary>
    public async Task<decimal> RecalcularValorTotalCompraAsync(int codigoCompra)
    {
        var db = await GetConnectionAsync();
        var compra = await db.FindAsync<Compra>(codigoCompra);
        if (compra is null)
            return 0m;

        var itens = await db.Table<ItemCompra>()
            .Where(i => i.CodigoCompra == codigoCompra)
            .ToListAsync();

        compra.ValorTotal = itens.Sum(i => i.ValorParcial);
        await db.UpdateAsync(compra);
        return compra.ValorTotal;
    }

    // =========================================================================
    // 4. CRUD DA TABELA ITEMCOMPRA (Create, Read, Update, Delete)
    // =========================================================================

    /// <summary>
    /// READ: Lista todos os itens pertencentes a uma compra específica, carregando os dados do Produto.
    /// </summary>
    public async Task<List<ItemCompra>> GetItensByCompraAsync(int codigoCompra)
    {
        var db = await GetConnectionAsync();
        var itens = await db.Table<ItemCompra>()
            .Where(i => i.CodigoCompra == codigoCompra)
            .ToListAsync();

        // Carrega o relacionamento ManyToOne (Produto) de cada item usando SQLiteNetExtensions
        foreach (var item in itens)
        {
            await db.GetChildrenAsync(item, recursive: false);
        }

        return itens;
    }

    /// <summary>
    /// CREATE / UPDATE: Adiciona um novo item à compra ou atualiza um item existente,
    /// controlando o estoque do produto e recalculando o ValorTotal da compra.
    /// </summary>
    public async Task<ItemCompra> SaveItemCompraAsync(ItemCompra item)
    {
        var db = await GetConnectionAsync();

        var produtoNovo = await db.FindAsync<Produto>(item.CodigoProduto)
            ?? throw new InvalidOperationException("Produto não encontrado no banco de dados.");

        // Calcula automaticamente o Valor Parcial = Preço Unitário x Quantidade
        item.ValorParcial = produtoNovo.Preco * item.Quantidade;

        if (item.CodigoItem == 0)
        {
            // CREATE: Verifica se há estoque suficiente
            if (item.Quantidade > produtoNovo.QtdEstoque)
            {
                throw new InvalidOperationException(
                    $"Estoque insuficiente para '{produtoNovo.NomeProduto}'. Disponível: {produtoNovo.QtdEstoque} un.");
            }

            // Desconta do estoque e insere o item
            produtoNovo.QtdEstoque -= item.Quantidade;
            await db.UpdateAsync(produtoNovo);
            await db.InsertAsync(item);
        }
        else
        {
            // UPDATE: Recupera o item antigo para ajustar a diferença de estoque
            var itemAntigo = await db.FindAsync<ItemCompra>(item.CodigoItem)
                ?? throw new InvalidOperationException("Item da compra não encontrado.");

            // 1. Devolve ao estoque a quantidade anterior
            var produtoAntigo = await db.FindAsync<Produto>(itemAntigo.CodigoProduto);
            if (produtoAntigo is not null)
            {
                produtoAntigo.QtdEstoque += itemAntigo.Quantidade;
                await db.UpdateAsync(produtoAntigo);
            }

            // 2. Recarrega o produto selecionado atualizado e verifica se há estoque para a nova quantidade
            produtoNovo = await db.FindAsync<Produto>(item.CodigoProduto)
                ?? throw new InvalidOperationException("Produto não encontrado.");

            if (item.Quantidade > produtoNovo.QtdEstoque)
            {
                // Desfaz a devolução caso o novo valor exceda o estoque
                if (produtoAntigo is not null)
                {
                    produtoAntigo.QtdEstoque -= itemAntigo.Quantidade;
                    await db.UpdateAsync(produtoAntigo);
                }
                throw new InvalidOperationException(
                    $"Estoque insuficiente para '{produtoNovo.NomeProduto}'. Disponível: {produtoNovo.QtdEstoque} un.");
            }

            // 3. Desconta a nova quantidade e atualiza o item
            produtoNovo.QtdEstoque -= item.Quantidade;
            await db.UpdateAsync(produtoNovo);

            item.ValorParcial = produtoNovo.Preco * item.Quantidade;
            await db.UpdateAsync(item);
        }

        // Atualiza o ValorTotal na tabela Compra
        await RecalcularValorTotalCompraAsync(item.CodigoCompra);

        item.Produto = produtoNovo;
        return item;
    }

    /// <summary>
    /// DELETE: Remove um item da compra, devolve sua quantidade ao estoque do produto
    /// e recalcula o ValorTotal da compra.
    /// </summary>
    public async Task DeleteItemCompraAsync(ItemCompra item)
    {
        var db = await GetConnectionAsync();
        var itemBanco = await db.FindAsync<ItemCompra>(item.CodigoItem);
        if (itemBanco is null)
            return;

        // Devolve a quantidade do item removido para o estoque do produto
        var produto = await db.FindAsync<Produto>(itemBanco.CodigoProduto);
        if (produto is not null)
        {
            produto.QtdEstoque += itemBanco.Quantidade;
            await db.UpdateAsync(produto);
        }

        await db.DeleteAsync(itemBanco);

        // Atualiza o ValorTotal da compra
        await RecalcularValorTotalCompraAsync(itemBanco.CodigoCompra);
    }

    // =========================================================================
    // AUXILIAR PARA APRESENTAÇÃO: POPULAR DADOS DE EXEMPLO
    // =========================================================================

    /// <summary>
    /// Insere registros iniciais de exemplo nas 4 tabelas caso o banco esteja vazio,
    /// facilitando a demonstração durante a apresentação do projeto.
    /// </summary>
    public async Task<bool> PopularDadosExemploAsync()
    {
        var db = await GetConnectionAsync();

        if (await db.Table<Cliente>().CountAsync() > 0 || await db.Table<Produto>().CountAsync() > 0)
            return false; // Já existem dados cadastrados

        // 1. Insere Clientes de exemplo
        var cliente1 = new Cliente { Nome = "Maria Oliveira", RG = 123456789, Telefone = "(11)98765-4321" };
        var cliente2 = new Cliente { Nome = "João Carlos Souza", RG = 987654321, Telefone = "(11)91234-5678" };
        await db.InsertAsync(cliente1);
        await db.InsertAsync(cliente2);

        // 2. Insere Produtos de exemplo
        var prod1 = new Produto { NomeProduto = "Notebook Dell Inspiron", Tipo = "Informática", Preco = 3500.00m, QtdEstoque = 10 };
        var prod2 = new Produto { NomeProduto = "Mouse Sem Fio Logitech", Tipo = "Periféricos", Preco = 120.00m, QtdEstoque = 25 };
        var prod3 = new Produto { NomeProduto = "Monitor LED 24 Pol", Tipo = "Informática", Preco = 890.00m, QtdEstoque = 8 };
        await db.InsertAsync(prod1);
        await db.InsertAsync(prod2);
        await db.InsertAsync(prod3);

        // 3. Insere uma Compra de exemplo para a cliente Maria
        var compra = new Compra
        {
            CodigoCliente = cliente1.CodigoCliente,
            DataCompra = DateTime.Today,
            ValorTotal = 0m
        };
        await db.InsertAsync(compra);

        // 4. Insere Itens na Compra usando SaveItemCompraAsync (já atualiza estoque e ValorTotal)
        await SaveItemCompraAsync(new ItemCompra
        {
            CodigoCompra = compra.CodigoCompra,
            CodigoProduto = prod1.CodigoProduto,
            Quantidade = 1
        });

        await SaveItemCompraAsync(new ItemCompra
        {
            CodigoCompra = compra.CodigoCompra,
            CodigoProduto = prod2.CodigoProduto,
            Quantidade = 2
        });

        return true;
    }
}
