namespace NitoAseo.Features.Programs.Signatures;

public enum SignatureStatus
{
    /// <summary>No se comprobó (sin ejecutable conocido, archivo enorme o aún pendiente).</summary>
    NotChecked,
    Valid,
    Unsigned,

    /// <summary>Tiene firma, pero está rota o el certificado no es de confianza.</summary>
    Invalid,
}
