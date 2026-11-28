namespace Ultima.Models.Core;

/// <summary>
/// Base recomendada: implementa <see cref="IModel"/> e aplica as regras comuns
/// (base no chão, encaixe entre partes, validação) via <see cref="ModelBuilder"/>.
/// </summary>
public abstract class ModelBase : IModel
{
    public abstract string Id { get; }
    public abstract string Name { get; }
    public virtual int Version => 1;
    public abstract string Category { get; }
    public int RequiredCoreApi => ModelCore.ApiVersion;

    public ModelDescriptor Build(ModelParams parameters)
    {
        var builder = new ModelBuilder(Id, Name, Version, Category, parameters ?? ModelParams.Default);
        Compose(builder);
        return builder.Build();
    }

    /// <summary>Descreve as partes do modelo usando o construtor comum.</summary>
    protected abstract void Compose(ModelBuilder b);
}
