namespace Ultima.Models.Core;

/// <summary>Versão do contrato. Um pacote de modelos só é carregado se pedir esta mesma versão.</summary>
public static class ModelCore
{
    /// <summary>Incrementar somente em mudança incompatível de <see cref="IModel"/>, <see cref="ModelBuilder"/> ou do formato do descritor.</summary>
    public const int ApiVersion = 1;
}

/// <summary>
/// Interface pública comum a todos os modelos 3D do jogo. Uma implementação vive numa DLL
/// própria (Ultima.Models.*), que depende só deste Core, e é descoberta em tempo de execução.
/// O modelo não desenha nada: devolve um <see cref="ModelDescriptor"/> (dados), que o
/// renderizador genérico do jogo transforma em malhas na GPU.
/// </summary>
public interface IModel
{
    /// <summary>Identificador estável e único, ex.: "tree.pine".</summary>
    string Id { get; }
    /// <summary>Nome legível.</summary>
    string Name { get; }
    /// <summary>Versão do próprio modelo (muda quando a forma muda).</summary>
    int Version { get; }
    /// <summary>Categoria: "vegetation", "rock", "character", "prop"...</summary>
    string Category { get; }
    /// <summary>Versão do Core para a qual o modelo foi escrito (<see cref="ModelCore.ApiVersion"/>).</summary>
    int RequiredCoreApi { get; }
    /// <summary>Monta a descrição do modelo. Não deve ter efeitos colaterais.</summary>
    ModelDescriptor Build(ModelParams parameters);
}
