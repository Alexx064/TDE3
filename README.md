# TDE – Banco de Dados Relacional .NET MAUI (`SQLApp - Gestão Comercial`)

Aplicação mobile e multiplataforma desenvolvida em **.NET MAUI** voltada para a gestão comercial, integrando um banco de dados relacional local via **SQLite** com os pacotes **`sqlite-net-pcl`** e **`SQLiteNetExtensions.Async`**.

---

## 1. Como Abrir e Executar no Visual Studio

1. Abra o **Visual Studio** e selecione **Abrir um projeto ou uma solução** (*Open a project or solution*).
2. Selecione o arquivo de solução:
   ```text
   C:\Users\alexj\.gemini\antigravity\scratch\GestaoComercialApp\GestaoComercialApp.sln
   ```
   *(ou `GestaoComercialApp.slnx`)*
3. Na barra superior do Visual Studio:
   - Para executar imediatamente no Windows: deixe selecionado **Windows Machine** e pressione **F5** (ou clique no botão verde **Iniciar**).
   - Para executar no Emulador Android: altere a estrutura de destino no botão de execução para **net10.0-android** (Emulador Android) e pressione **F5**.

---

## 2. Roteiro para Apresentação (Arquitetura do Código)

O código foi estruturado de forma simples, didática e 100% comentada em português, dividido em 3 camadas fáceis de apresentar:

### Passo 1: Modelo Lógico Relacional (`Models/`)
Mostre como as 4 tabelas do diagrama do PDF foram mapeadas com atributos do `SQLite` e `SQLiteNetExtensions`:
- **`Models/Cliente.cs`** (`[Table("Cliente")]`):
  - `CodigoCliente` (`[PrimaryKey, AutoIncrement]` - `INT`)
  - `Nome` (`[MaxLength(50), NotNull]` - `NVARCHAR(50)`)
  - `RG` (`[NotNull]` - `INT(10)`)
  - `Telefone` (`[MaxLength(14), NotNull]` - `NVARCHAR(14)`)
  - Relacionamento `(1,1)` -> `(1,n)`: `[OneToMany]` com `List<Compra> Compras`
- **`Models/Produto.cs`** (`[Table("Produto")]`):
  - `CodigoProduto` (`[PrimaryKey, AutoIncrement]` - `INT`)
  - `NomeProduto` (`[MaxLength(50), NotNull]` - `NVARCHAR(50)`)
  - `Tipo` (`[MaxLength(50), NotNull]` - `NVARCHAR(50)`)
  - `Preco` (`[NotNull]` - `MONEY` / `decimal`)
  - `QtdEstoque` (`[NotNull]` - `INT`)
  - Relacionamento `(1,1)` -> `(1,n)`: `[OneToMany]` com `List<ItemCompra> ItensCompra`
- **`Models/Compra.cs`** (`[Table("Compra")]`):
  - `CodigoCompra` (`[PrimaryKey, AutoIncrement]` - `INT(10)`)
  - `DataCompra` (`[NotNull]` - `DATE` / `DateTime`)
  - `ValorTotal` (`[NotNull]` - `MONEY` / `decimal`)
  - `CodigoCliente` (`[ForeignKey(typeof(Cliente)), NotNull]` - `INT`)
  - Relacionamentos `[ManyToOne]` com `Cliente` e `[OneToMany]` com `List<ItemCompra> ItensCompra`
- **`Models/ItemCompra.cs`** (`[Table("ItemCompra")]`):
  - `CodigoItem` (`[PrimaryKey, AutoIncrement]` - `INT`)
  - `CodigoProduto` (`[ForeignKey(typeof(Produto)), NotNull]` - `INT`)
  - `CodigoCompra` (`[ForeignKey(typeof(Compra)), NotNull]` - `INT(10)`)
  - `Quantidade` (`[NotNull]` - `INT`)
  - `ValorParcial` (`[NotNull]` - `MONEY` / `decimal`)
  - Relacionamentos `[ManyToOne]` com `Produto` e `Compra`

### Passo 2: Serviço de Banco de Dados e CRUD das 4 Tabelas (`Services/DatabaseService.cs`)
Mostre a classe `DatabaseService`:
- **`GetConnectionAsync()`**: Abre/cria o banco `gestao_comercial.db3`, habilita `PRAGMA foreign_keys = ON;` e executa `CreateTableAsync` para as 4 tabelas.
- **Seção 1 – CRUD de `Cliente`**: `GetClientesAsync`, `SaveClienteAsync`, `DeleteClienteAsync`.
- **Seção 2 – CRUD de `Produto`**: `GetProdutosAsync`, `SaveProdutoAsync`, `DeleteProdutoAsync`.
- **Seção 3 – CRUD de `Compra`**: `GetComprasAsync` (usando `GetAllWithChildrenAsync<Compra>(recursive: true)` do `SQLiteNetExtensions.Async`), `SaveCompraAsync`, `DeleteCompraAsync`.
- **Seção 4 – CRUD de `ItemCompra`**: `GetItensByCompraAsync`, `SaveItemCompraAsync`, `DeleteItemCompraAsync` (calculando automaticamente `ValorParcial = Preco * Quantidade`, descontando/devolvendo `QtdEstoque` do `Produto` e recalculando o `ValorTotal` da `Compra`).

### Passo 3: Menu Principal, Validações de Back-End e Telas (`Views/`)
1. **Menu Principal (`MainPage.xaml` / `MainPage.xaml.cs` e `AppShell.xaml`)**:
   - Dá acesso direto às páginas de **Cadastro de Clientes**, **Cadastro de Produtos** e **Compra**.
   - Inclui o botão **"Carregar Dados de Exemplo (Para Apresentação)"** que popula automaticamente as 4 tabelas para demonstração rápida.
2. **Validações no Back-End antes de acessar o banco**:
   - `Views/ClientesPage.xaml.cs` -> método `ObterClienteValidadoAsync()`
   - `Views/ProdutosPage.xaml.cs` -> método `ObterProdutoValidadoAsync()`
   - `Views/ComprasPage.xaml.cs` -> métodos `ObterCompraValidadaAsync()` e `ObterItemCompraValidadoAsync()`
