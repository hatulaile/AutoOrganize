using AutoOrganize.Library.Services.PathNameGenerators.Contexts;

namespace AutoOrganize.Library.Services.PathNameGenerators.Tokens;

internal sealed class FileFieldToken : IFileNameToken<FileNameGenerationContext>
{
    private readonly FileNameTokenType _type;

    public FileFieldToken(FileNameTokenType type)
    {
        _type = type;
    }

    public bool Append(ref FileNameBuilder builder, in FileNameGenerationContext context)
    {
        int start = builder.Length;
        var name = context.File.FileInfo.Name.AsSpan();
        builder.AppendValidName(_type == FileNameTokenType.Extension
            ? Path.GetExtension(name).TrimStart('.')
            : Path.GetFileNameWithoutExtension(name));

        return builder.Length > start;
    }
}
