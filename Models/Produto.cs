using SQLite;
using SQLiteNetExtensions.Attributes;

namespace GestaoComercialApp.Models;

/// <summary>
/// Representa a tabela "Produto" do Modelo Lógico Relacional.
/// Possui relacionamento 1:N (Um para Muitos) com a tabela "ItemCompra".
/// </summary>
[Table("Produto")]
public class Produto
{
    /// <summary>
    /// Chave Primária (PK) com incremento automático.
    /// Modelo Lógico: Codigo Produto (INT).
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int CodigoProduto { get; set; }

    /// <summary>
    /// Nome do produto (obrigatório, máximo de 50 caracteres).
    /// Modelo Lógico: Nome Produto NVARCHAR(50).
    /// </summary>
    [MaxLength(50), NotNull]
    public string NomeProduto { get; set; } = string.Empty;

    /// <summary>
    /// Tipo ou categoria do produto (obrigatório, máximo de 50 caracteres).
    /// Modelo Lógico: Tipo NVARCHAR(50).
    /// </summary>
    [MaxLength(50), NotNull]
    public string Tipo { get; set; } = string.Empty;

    /// <summary>
    /// Preço unitário do produto.
    /// Modelo Lógico: Preço MONEY (mapeado como decimal no C#).
    /// </summary>
    [NotNull]
    public decimal Preco { get; set; }

    /// <summary>
    /// Quantidade disponível em estoque.
    /// Modelo Lógico: QtdEstoque INT.
    /// </summary>
    [NotNull]
    public int QtdEstoque { get; set; }

    /// <summary>
    /// Relacionamento (1,1) -> (1,n) com a tabela ItemCompra:
    /// Um Produto pode estar presente em vários Itens de Compra.
    /// </summary>
    [OneToMany(CascadeOperations = CascadeOperation.All)]
    public List<ItemCompra> ItensCompra { get; set; } = new();

    /// <summary>
    /// Propriedade auxiliar (ignorada pelo SQLite) para exibir o produto formatado no Picker.
    /// </summary>
    [Ignore]
    public string ResumoDisplay => $"#{CodigoProduto} - {NomeProduto} ({Preco:C2} | Estoque: {QtdEstoque})";
}
