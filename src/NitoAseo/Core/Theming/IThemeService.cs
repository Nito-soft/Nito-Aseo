using System;

namespace NitoAseo.Core.Theming;

public interface IThemeService
{
    /// <summary>Lo que eligió el usuario (Auto / Claro / Oscuro).</summary>
    AppThemeMode Mode { get; }

    /// <summary>El tema que se ve realmente ahora mismo.</summary>
    bool IsDark { get; }

    /// <summary>Se dispara solo cuando el tema visible cambia de verdad.</summary>
    event EventHandler? EffectiveThemeChanged;

    void SetMode(AppThemeMode mode);

    /// <summary>Llamar cuando Windows avisa de un cambio de tema. Solo actúa en modo Auto.</summary>
    void RefreshFromSystem();
}
