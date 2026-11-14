using SQLite;
using SQLiteNetExtensions.Attributes;

namespace GestaoComercialApp.Models;

/// <summary>
/// Representa a tabela "Cliente" do Modelo Lógico Relacional.
/// Possui relacionamento 1:N (Um para Muitos) com a tabela "Compra".
/// </summary>
[Table("Cliente")]
public class Cliente
{
    /// <summary>
    /// Chave Primária (PK) com incremento automático.
    /// Modelo Lógico: Codigo Cliente (INT).
    /// </summary>
    [PrimaryKey, AutoIncrement]
    public int CodigoCliente { get; set; }

    /// <summary>
    /// Nome do cliente (obrigatório, máximo de 50 caracteres).
    /// Modelo Lógico: Nome NVARCHAR(50).
    /// </summary>
    [MaxLength(50), NotNull]
    public string Nome { get; set; } = string.Empty;

    /// <summary>
    /// Número do RG do cliente (até 10 dígitos numéricos).
    /// Modelo Lógico: RG INT(10). Usamos 'long' para suportar até 10 dígitos sem estouro de inteiro.
    /// </summary>
    [NotNull]
    public long RG { get; set; }

    /// <summary>
    /// Telefone de contato do cliente (máximo de 14 caracteres).
    /// Modelo Lógico: Telefone NVARCHAR(14).
    /// </summary>
    [MaxLength(14), NotNull]
    public string Telefone { get; set; } = string.Empty;

    /// <summary>
    /// Relacionamento (1,1) -> (1,n) com a tabela Compra:
    /// Um Cliente pode realizar várias Compras.
    /// </summary>
    [OneToMany(CascadeOperations = CascadeOperation.All)]
    public List<Compra> Compras { get; set; } = new();

    /// <summary>
    /// Propriedade auxiliar (ignorada pelo SQLite) para exibir o cliente formatado no Picker.
    /// </summary>
    [Ignore]
    public string ResumoDisplay => $"#{CodigoCliente} - {Nome} (RG: {RG})";
}
