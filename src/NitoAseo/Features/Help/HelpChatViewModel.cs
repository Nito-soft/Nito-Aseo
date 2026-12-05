using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using NitoAseo.Core.Explanations;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Help.Texts;

namespace NitoAseo.Features.Help;

/// <summary>
/// Mini-chat de ayuda. Todo ocurre en el hilo de la interfaz y en memoria:
/// no hay red, ni hilos, ni temporizadores. Mientras el panel está cerrado no hace nada.
/// </summary>
public sealed class HelpChatViewModel : ObservableObject, IDisposable
{
    private const int MaxMessages = 60;
    private const int MaxInputLength = 300;

    private readonly HelpEngine _engine;
    private readonly ExplanationService _explanations;
    private readonly Action<HelpAction> _runAction;
    private string _input = string.Empty;
    private bool _isOpen;

    public HelpChatViewModel(HelpEngine engine, ExplanationService explanations, Action<HelpAction> runAction)
    {
        _engine = engine;
        _explanations = explanations;
        _runAction = runAction;
        _explanations.ModeChanged += OnModeChanged;

        ToggleCommand = new RelayCommand(() => IsOpen = !IsOpen);
        CloseCommand = new RelayCommand(() => IsOpen = false);
        SendCommand = new RelayCommand(() => Ask(Input), () => !string.IsNullOrWhiteSpace(Input));
        AskCommand = new RelayCommand<string>(Ask);
        RunActionCommand = new RelayCommand<ChatMessage>(m => _runAction(m.Action));
        ClearCommand = new RelayCommand(Clear);
    }

    /// <summary>Se lanza tras añadir un mensaje (la vista baja el scroll al final).</summary>
    public event EventHandler? MessageAdded;

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public IHelpTexts Texts => _explanations.Pick<IHelpTexts>(CalmHelpTexts.Instance, TechnicalHelpTexts.Instance);

    public IReadOnlyList<string> Suggestions => Texts.Suggestions;

    public RelayCommand ToggleCommand { get; }

    public RelayCommand CloseCommand { get; }

    public RelayCommand SendCommand { get; }

    public RelayCommand<string> AskCommand { get; }

    public RelayCommand<ChatMessage> RunActionCommand { get; }

    public RelayCommand ClearCommand { get; }

    public bool IsOpen
    {
        get => _isOpen;
        set
        {
            if (!SetProperty(ref _isOpen, value))
                return;

            // El saludo se crea la primera vez que se abre: si nunca se usa, no cuesta nada.
            if (value && Messages.Count == 0)
                AddBot(t => t.Welcome, HelpAction.None);
        }
    }

    public string Input
    {
        get => _input;
        set
        {
            if (SetProperty(ref _input, value ?? string.Empty))
                SendCommand.RaiseCanExecuteChanged();
        }
    }

    public void Ask(string? question)
    {
        question = question?.Trim();
        if (string.IsNullOrEmpty(question))
            return;

        if (question.Length > MaxInputLength)
            question = question[..MaxInputLength];

        IsOpen = true;
        Add(ChatMessage.FromUser(question, Texts));
        var reply = _engine.Answer(question);
        AddBot(t => t.Answer(reply.Topic), reply.Action);
        Input = string.Empty;
    }

    private void Clear()
    {
        Messages.Clear();
        AddBot(t => t.Welcome, HelpAction.None);
    }

    private void AddBot(Func<IHelpTexts, string> render, HelpAction action)
        => Add(ChatMessage.FromBot(render, action, Texts));

    private void Add(ChatMessage message)
    {
        Messages.Add(message);
        while (Messages.Count > MaxMessages)
            Messages.RemoveAt(0);
        MessageAdded?.Invoke(this, EventArgs.Empty);
    }

    private void OnModeChanged(object? sender, EventArgs e)
    {
        var texts = Texts;
        foreach (var message in Messages)
            message.RefreshText(texts);
        OnPropertyChanged(nameof(Texts));
        OnPropertyChanged(nameof(Suggestions));
    }

    public void Dispose() => _explanations.ModeChanged -= OnModeChanged;
}
