using System;
using NitoAseo.Core.Mvvm;

namespace NitoAseo.Core.Explanations;

/// <summary>
/// Fuente única del modo de explicación. No guarda textos de las funcionalidades:
/// cada una tiene su propio catálogo (Tranquilo / Técnico) y elige con <see cref="Pick{T}"/>.
///
/// Cambiar de modo NO recarga datos: solo avisa (evento + PropertyChanged) y cada
/// vista vuelve a pedir sus textos. Coste: unas pocas notificaciones, cero lecturas.
/// </summary>
public sealed class ExplanationService : ObservableObject
{
    private ExplanationMode _mode;

    public ExplanationService(ExplanationMode initialMode)
    {
        _mode = initialMode;
    }

    public event EventHandler? ModeChanged;

    public ExplanationMode Mode
    {
        get => _mode;
        set
        {
            if (!SetProperty(ref _mode, value))
                return;

            OnPropertyChanged(nameof(App));
            ModeChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Textos generales de la app (p. ej. "¿Qué es Nito-Aseo?").</summary>
    public IAppTexts App => Pick(AppTexts.Calm, AppTexts.Technical);

    public T Pick<T>(T calm, T technical) => _mode == ExplanationMode.Technical ? technical : calm;
}
