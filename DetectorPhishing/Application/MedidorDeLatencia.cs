using System.Collections.Concurrent;
using System.Diagnostics;
using DetectorPhishing.Domain;

namespace DetectorPhishing.Application;

/// <summary>
/// Mede o intervalo entre a captura da mensagem e a conclusão da gravação do
/// relatório (tarefa 30.6 do Plano da Fase 5). Mantém somente instantes em
/// memória e não altera o fluxo de análise, a notificação ou o conteúdo do
/// relatório. Não registra remetente, corpo, hyperlinks ou tokens.
/// </summary>
public sealed class MedidorDeLatencia
{
    private readonly ConcurrentDictionary<ConteudoRelevante, long> _capturas = new();
    private readonly Action<long>? _aoMedir;

    public MedidorDeLatencia(Action<long>? aoMedir = null)
    {
        _aoMedir = aoMedir;
    }

    /// <summary>
    /// Registra o instante inicial da captura, antes da obtenção e da extração
    /// do conteúdo, para que essas etapas entrem na medição.
    /// </summary>
    public long IniciarCaptura() => Stopwatch.GetTimestamp();

    /// <summary>
    /// Associa a mensagem já extraída ao instante em que sua captura começou.
    /// Deve ser chamado uma única vez por instância de conteúdo.
    /// </summary>
    public void RegistrarCaptura(ConteudoRelevante conteudo, long instanteCaptura)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        _capturas[conteudo] = instanteCaptura;
    }

    /// <summary>
    /// Encerra a medição quando o relatório foi gravado com sucesso. Retorna o
    /// intervalo em milissegundos ou <c>null</c> quando a mensagem não foi
    /// marcada como capturada.
    /// </summary>
    public long? ConcluirRelatorio(ConteudoRelevante conteudo)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        if (!_capturas.TryRemove(conteudo, out var inicio))
            return null;

        var milissegundos = (long)Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
        _aoMedir?.Invoke(milissegundos);
        return milissegundos;
    }

    /// <summary>
    /// Remove a marca de uma mensagem que não gerou relatório ou cuja
    /// gravação falhou, evitando que a marca permaneça em memória.
    /// </summary>
    public void Descartar(ConteudoRelevante conteudo)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        _capturas.TryRemove(conteudo, out _);
    }
}
