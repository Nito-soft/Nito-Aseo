namespace NitoAseo.Features.Programs.Signatures;

public interface ISignatureVerifier
{
    SignatureStatus Verify(string? filePath);
}
