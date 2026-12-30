using TrainLab.SharedKernel.Contracts.Imports;

namespace TrainLab.Modules.Import.Parsing;

public interface IFitParser
{
    /// <exception cref="InvalidFitFileException">The file is not a valid, complete activity file.</exception>
    ParsedActivity Parse(Stream stream);
}

public sealed class InvalidFitFileException(string message, Exception? inner = null)
    : Exception(message, inner);