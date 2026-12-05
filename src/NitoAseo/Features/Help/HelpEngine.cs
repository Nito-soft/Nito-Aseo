using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace NitoAseo.Features.Help;

/// <summary>
/// "Motor" de ayuda 100 % local: normaliza la pregunta, busca palabras clave (raíces) y
/// elige el tema con más puntos. Sin red, sin modelos, sin dependencias: unos microsegundos
/// por pregunta y unos pocos KB de memoria.
///
/// Reglas:
///   • Una clave de varias palabras pesa más (más específica): "desinstal nito" (2) gana a "desinstal" (1).
///   • Cada palabra clave es una RAÍZ: "desinstal" encaja con desinstalar, desinstalo, desinstalarla...
///   • Temas genéricos (qué es Nito-Aseo, secciones, saludo) puntúan a la mitad para no tapar a los concretos.
///   • Si las señales de "fuera de la app" (hardware, Windows...) superan a las de la app → OutOfScope.
/// </summary>
public sealed class HelpEngine
{
    private sealed record Rule(HelpTopic Topic, HelpAction Action, double Weight, string[][] Keywords);

    // El orden importa solo en empates: los temas más específicos van primero.
    private static readonly Rule[] Rules =
    {
        Make(HelpTopic.UninstallSelf, HelpAction.OpenPrograms, 1,
            "desinstal nito", "borr nito", "elimin nito", "quit nito", "desinstal la app", "desinstal esta app",
            "desinstal la aplicacion", "desinstal esta aplicacion", "borr esta app", "elimin esta app", "quit esta app", "borr esta aplicacion", "elimin esta aplicacion", "desinstalarla", "borrarla", "eliminarla",
            "ya no la quiero", "ya no quiero nito", "me aburr", "quitar la app", "borrar la app", "eliminar la app"),
        Make(HelpTopic.MarkNormal, HelpAction.OpenDownloads, 1,
            "es normal para mi", "normal", "marc", "lista de confianza", "confianza", "no vuelva a avisar",
            "deje de avisar", "dejar de avisar", "revert", "deshacer", "quitar de la lista"),
        Make(HelpTopic.QuickScan, HelpAction.None, 1,
            "analisis rapido", "defender", "analiz", "escane"),
        Make(HelpTopic.Antivirus, HelpAction.None, 1,
            "antivirus", "virus", "malware", "detecta virus", "es un antivirus"),
        Make(HelpTopic.Downloads, HelpAction.OpenDownloads, 1,
            "descarg", "vigilan", "alerta", "aviso", "archivo nuevo", "archivo descargado", "tarjeta amarilla"),
        // «Mi PC va lenta»: no prometemos milagros, pero sí lo que la app puede hacer (temporales y programas).
        Make(HelpTopic.SlowPc, HelpAction.OpenTemp, 1.2,
            "lent", "va lento", "va lenta", "muy lento", "se traba", "congel", "se cuelga", "rendimiento", "acelerar", "mas rapido", "optimizar"),
        Make(HelpTopic.TempFiles, HelpAction.OpenTemp, 1,
            "temporal", "carpeta temp", "liberar espacio", "disco lleno", "lleno", "poco espacio", "espacio", "limpi", "analizar temporales", "limpieza rapida",
            "archivos basura", "cache"),
        Make(HelpTopic.UninstallProgram, HelpAction.OpenPrograms, 1,
            "desinstal", "quit program", "borr program", "elimin program", "desinstalar seleccionados"),
        Make(HelpTopic.Programs, HelpAction.OpenPrograms, 1,
            "program", "instalad", "categor", "sospechos", "esencial", "innecesari", "basura", "firma",
            "controlador", "driver", "aplicaciones instaladas"),
        Make(HelpTopic.ExplanationMode, HelpAction.None, 1,
            "tranquil", "tecnic", "modo de explicacion", "explicacion", "lenguaje", "sencill", "complicad"),
        Make(HelpTopic.TextSize, HelpAction.OpenHome, 1,
            "letra", "tamano", "grande", "pequen", "chiquit", "no veo", "no se ve", "veo mal", "zoom", "lupa",
            "gafas", "lentes", "anteojos", "agrand", "achic", "leer"),
        Make(HelpTopic.Theme, HelpAction.None, 1,
            "tema", "oscur", "claro", "color", "modo noche", "modo oscuro", "modo claro", "negro", "blanco"),
        Make(HelpTopic.Tutorial, HelpAction.StartTutorial, 1,
            "tutorial", "guia", "repet", "recorrido", "introduccion", "ver otra vez"),
        Make(HelpTopic.Resources, HelpAction.None, 1,
            "consum", "recurso", "segundo plano", "bateri", "ligera", "pesad", "cuanta memoria", "gasta"),
        Make(HelpTopic.Privacy, HelpAction.None, 1,
            "privacid", "mis datos", "datos", "envia", "internet", "conexion", "nube", "espia"),
        Make(HelpTopic.Registry, HelpAction.None, 1,
            "registro", "regedit"),
        Make(HelpTopic.Sections, HelpAction.OpenHome, 0.5,
            "seccion", "que hace cada", "menu", "modulo", "partes", "inicio", "barra lateral"),
        Make(HelpTopic.WhatIs, HelpAction.OpenHome, 0.5,
            "que es nito", "nito aseo", "nito", "para que sirve nito", "para que sirve la app", "para que sirve esto",
            "que haces", "quien eres", "que puedes hacer", "que sabes"),
        Make(HelpTopic.Thanks, HelpAction.None, 0.5,
            "gracias", "genial", "perfecto", "vale", "ok"),
        Make(HelpTopic.Greeting, HelpAction.None, 0.5,
            "hola", "buenas", "buenos dias", "buenas tardes", "buenas noches", "hey", "saludos"),
    };

    /// <summary>Señales de que la duda es sobre el PC, Windows u otro tema, no sobre la app.</summary>
    private static readonly string[][] OutOfScopeKeywords = Split(
        "ram", "memoria ram", "disco", "ssd", "pantalla azul", "bsod",
        "hacke", "wifi", "sin internet", "internet lent", "impresor", "bios", "procesador", "cpu", "tarjeta grafica",
        "gpu", "teclado", "raton", "mouse", "calient", "temperatura", "ventilador", "formate", "windows update",
        "actualiz windows", "contrasen", "correo", "excel", "minecraft", "receta", "clima", "chiste", "noticia",
        "matematic", "no enciende", "no arranca", "pantalla negra", "no tengo sonido", "sonido", "microfono",
        "camara", "bluetooth", "juego", "tengo virus", "tiene virus", "infectad", "me robaron", "overclock", "instalar windows", "reinstalar windows", "licencia de windows");

    public HelpReply Answer(string question)
    {
        var tokens = Tokenize(question);
        if (tokens.Length == 0)
            return new HelpReply(HelpTopic.NotUnderstood, HelpAction.None);

        Rule? best = null;
        double bestScore = 0;
        foreach (var rule in Rules)
        {
            double score = rule.Keywords.Sum(k => Matches(tokens, k) ? k.Length : 0) * rule.Weight;
            if (score > bestScore)
            {
                best = rule;
                bestScore = score;
            }
        }

        double outScore = OutOfScopeKeywords.Sum(k => Matches(tokens, k) ? k.Length : 0);
        if (outScore > bestScore)
            return new HelpReply(HelpTopic.OutOfScope, HelpAction.None);

        return best is null
            ? new HelpReply(HelpTopic.NotUnderstood, HelpAction.None)
            : new HelpReply(best.Topic, best.Action);
    }

    /// <summary>Minúsculas, sin tildes (á→a, ñ→n), sin signos, separado en palabras.</summary>
    public static string[] Tokenize(string text)
    {
        var decomposed = text.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var c in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(c);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;
            sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
        }

        return sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    // ¿Aparece la secuencia de raíces seguida en la frase? (cada raíz = prefijo de una palabra)
    private static bool Matches(string[] tokens, string[] keyword)
    {
        for (int i = 0; i + keyword.Length <= tokens.Length; i++)
        {
            bool all = true;
            for (int j = 0; j < keyword.Length && all; j++)
                all = tokens[i + j].StartsWith(keyword[j], StringComparison.Ordinal);
            if (all)
                return true;
        }

        return false;
    }

    private static Rule Make(HelpTopic topic, HelpAction action, double weight, params string[] keywords)
        => new(topic, action, weight, Split(keywords));

    private static string[][] Split(params string[] keywords)
        => keywords.Select(k => k.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToArray();
}
