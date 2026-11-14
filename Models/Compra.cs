using SQLite;
using SQLiteNetExtensions.Attributes;

namespace GestaoComercialApp.Models;

/// <summary>
/// Representa a tabela "Compra" do Modelo Lógico Relacional.
/// Vincula um Cliente (N:1) a vários Itens de Compra (1:N).
/// </summary>
[Table("Compra")]
public class Compra
{
    /// <summary>
    /// Chave Primária (PK) com incremento automático.
    /// Modelo Lógico: Codigo Compra INT(10).
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int CodigoCompra { get; set; }

    /// <summary>
    /// Data em que a compra foi realizada.
    /// Modelo Lógico: Data Compra DATE.
    /// </summary>
    [NotNull]
    public DateTime DataCompra { get; set; } = DateTime.Today;

    /// <summary>
    /// Soma dos valores parciais de todos os itens da compra.
    /// Modelo Lógico: Valor Total MONEY.
    /// </summary>
    [NotNull]
    public decimal ValorTotal { get; set; }

    /// <summary>
    /// Chave Estrangeira (FK) que referencia a tabela Cliente.
    /// Modelo Lógico: Codigo Cliente INT.
    /// </summary>
    [ForeignKey(typeof(Cliente)), NotNull]
    public int CodigoCliente { get; set; }

    /// <summary>
    /// Propriedade de navegação do relacionamento N:1 com Cliente (SQLiteNetExtensions).
    /// </summary>
    [ManyToOne]
    public Cliente? Cliente { get; set; }

    /// <summary>
    /// Propriedade de navegação do relacionamento 1:N com ItemCompra (SQLiteNetExtensions).
    /// Uma Compra possui vários Itens de Compra.
    /// </summary>
    [OneToMany(CascadeOperations = CascadeOperation.All)]
    public List<ItemCompra> ItensCompra { get; set; } = new();

    /// <summary>
    /// Propriedade auxiliar (ignorada no banco) para exibir o nome do cliente na listagem.
    /// </summary>
    [Ignore]
    public string NomeCliente => Cliente?.Nome ?? $"Cliente #{CodigoCliente}";

    /// <summary>
    /// Propriedade auxiliar (ignorada no banco) para exibir a quantidade de itens da compra.
    /// </summary>
    [Ignore]
    public int QuantidadeItens => ItensCompra?.Count ?? 0;
}
