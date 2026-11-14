using SQLite;
using SQLiteNetExtensions.Attributes;

namespace GestaoComercialApp.Models;

/// <summary>
/// Representa a tabela "ItemCompra" do Modelo Lógico Relacional.
/// Tabela associativa que liga uma "Compra" a um "Produto" com sua quantidade e valor parcial.
/// </summary>
[Table("ItemCompra")]
public class ItemCompra
{
    /// <summary>
    /// Chave Primária (PK) com incremento automático.
    /// Modelo Lógico: CodigoItem INT.
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int CodigoItem { get; set; }

    /// <summary>
    /// Chave Estrangeira (FK) que referencia a tabela Produto.
    /// Modelo Lógico: Codigo Produto INT.
    /// </summary>
    [ForeignKey(typeof(Produto)), NotNull]
    public int CodigoProduto { get; set; }

    /// <summary>
    /// Chave Estrangeira (FK) que referencia a tabela Compra.
    /// Modelo Lógico: Codigo Compra INT(10).
    /// </summary>
    [ForeignKey(typeof(Compra)), NotNull]
    public int CodigoCompra { get; set; }

    /// <summary>
    /// Quantidade comprada daquele produto.
    /// Modelo Lógico: Quantidade INT.
    /// </summary>
    [NotNull]
    public int Quantidade { get; set; }

    /// <summary>
    /// Valor subtotal do item (Preço do Produto x Quantidade).
    /// Modelo Lógico: Valor Parcial MONEY.
    /// </summary>
    [NotNull]
    public decimal ValorParcial { get; set; }

    /// <summary>
    /// Propriedade de navegação do relacionamento N:1 com Produto (SQLiteNetExtensions).
    /// </summary>
    [ManyToOne]
    public Produto? Produto { get; set; }

    /// <summary>
    /// Propriedade de navegação do relacionamento N:1 com Compra (SQLiteNetExtensions).
    /// </summary>
    [ManyToOne]
    public Compra? Compra { get; set; }

    /// <summary>
    /// Propriedade auxiliar (ignorada no banco) para mostrar o nome do produto na tela.
    /// </summary>
    [Ignore]
    public string NomeProduto => Produto?.NomeProduto ?? $"Produto #{CodigoProduto}";
}
