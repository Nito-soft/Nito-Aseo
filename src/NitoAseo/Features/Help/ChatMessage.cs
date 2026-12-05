using System;
using NitoAseo.Core.Mvvm;
using NitoAseo.Features.Help.Texts;

namespace NitoAseo.Features.Help;

/// <summary>
/// Una burbuja del chat. Las respuestas guardan una "receta" (Func) en vez del texto final:
/// al cambiar Tranquilo/Técnico se vuelven a escribir sin preguntar otra vez.
/// </summary>
public sealed class ChatMessage : ObservableObject
{
    private readonly Func<IHelpTexts, string> _render;
    private string _text;
    private string _actionLabel;

    private ChatMessage(bool isUser, Func<IHelpTexts, string> render, HelpAction action, IHelpTexts texts)
    {
        IsUser = isUser;
        _render = render;
        Action = action;
        _text = render(texts);
        _actionLabel = texts.ActionLabel(action);
    }

    public static ChatMessage FromUser(string text, IHelpTexts texts) => new(true, _ => text, HelpAction.None, texts);

    public static ChatMessage FromBot(Func<IHelpTexts, string> render, HelpAction action, IHelpTexts texts)
        => new(false, render, action, texts);

    public bool IsUser { get; }

    public string Author => IsUser ? "TÚ" : "NITO-ASEO";

    public HelpAction Action { get; }

    public bool HasAction => Action != HelpAction.None;

    public string Text
    {
        get => _text;
        private set => SetProperty(ref _text, value);
    }

    public string ActionLabel
    {
        get => _actionLabel;
        private set => SetProperty(ref _actionLabel, value);
    }

    public void RefreshText(IHelpTexts texts)
    {
        Text = _render(texts);
        ActionLabel = texts.ActionLabel(Action);
    }
}
