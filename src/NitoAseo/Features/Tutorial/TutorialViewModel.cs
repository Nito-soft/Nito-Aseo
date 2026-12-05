using System;
using System.Collections.Generic;
using NitoAseo.Core.Mvvm;

namespace NitoAseo.Features.Tutorial;

public sealed class TutorialViewModel : ObservableObject
{
    private readonly IReadOnlyList<TutorialStep> _steps;
    private readonly Action _onClosed;
    private int _index;
    private bool _isOpen;

    /// <param name="onClosed">Se llama al terminar o saltar (para guardar "ya visto").</param>
    public TutorialViewModel(IReadOnlyList<TutorialStep> steps, Action onClosed)
    {
        if (steps.Count == 0)
            throw new ArgumentException("El tutorial necesita al menos un paso.", nameof(steps));

        _steps = steps;
        _onClosed = onClosed;

        StartCommand = new RelayCommand(Start);
        NextCommand = new RelayCommand(Next);
        BackCommand = new RelayCommand(Back, () => _index > 0);
        SkipCommand = new RelayCommand(Close);
    }

    /// <summary>
    /// Lo pone la ventana principal: muestra el módulo que pide un paso (o, con null, vuelve
    /// al módulo que estaba abierto antes del tutorial). El tutorial no conoce los módulos.
    /// </summary>
    public Action<string?>? ShowModule { get; set; }

    public RelayCommand StartCommand { get; }

    public RelayCommand NextCommand { get; }

    public RelayCommand BackCommand { get; }

    public RelayCommand SkipCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        private set => SetProperty(ref _isOpen, value);
    }

    public TutorialStep? CurrentStep => IsOpen ? _steps[_index] : null;

    public string StepCounter => $"{_index + 1} / {_steps.Count}";

    public bool IsLastStep => _index == _steps.Count - 1;

    public string NextLabel => IsLastStep ? "Terminar" : "Siguiente";

    public void Start()
    {
        _index = 0;
        IsOpen = true;
        RaiseStepChanged();
    }

    private void Next()
    {
        if (IsLastStep)
        {
            Close();
            return;
        }

        _index++;
        RaiseStepChanged();
    }

    private void Back()
    {
        if (_index == 0)
            return;

        _index--;
        RaiseStepChanged();
    }

    private void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        ShowModule?.Invoke(null);
        RaiseStepChanged();
        _onClosed();
    }

    private void RaiseStepChanged()
    {
        // Primero se cambia de módulo; el velo mide el resaltado después del layout.
        if (IsOpen)
            ShowModule?.Invoke(_steps[_index].ModuleId);

        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(StepCounter));
        OnPropertyChanged(nameof(IsLastStep));
        OnPropertyChanged(nameof(NextLabel));
        BackCommand.RaiseCanExecuteChanged();
    }
}
