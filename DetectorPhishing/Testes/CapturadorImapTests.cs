using DetectorPhishing.Infrastructure;
using MailKit;
using Xunit;

namespace DetectorPhishing.Testes;

public static class CapturadorImapTests
{
    [Fact]
    public static void PrimeiroUidDoMonitoramentoIgnoraMensagensExistentes()
    {
        var primeiroUidNovo = CapturadorImap.DeterminarPrimeiroUid(uidNext: 42);

        Assert.Equal(42u, primeiroUidNovo);
        Assert.False(CapturadorImap.DeveCapturar(41, primeiroUidNovo, Array.Empty<string>()));
        Assert.True(CapturadorImap.DeveCapturar(42, primeiroUidNovo, Array.Empty<string>()));
    }

    [Fact]
    public static void ConsultaUidNovoAbrangeDoMarcoAoMaisRecenteSemUsarUidNextEmCache()
    {
        var consulta = CapturadorImap.CriarConsultaUidsNovos(42);
        var faixa = Assert.IsType<UniqueIdRange>(consulta.Uids);

        Assert.Equal("42:*", faixa.ToString());
    }

    [Fact]
    public static void MarcadorGoogleTrashEhIgnorado()
    {
        Assert.True(CapturadorImap.PossuiMarcadorLixeira(new[] { "\\Trash" }));
        Assert.False(CapturadorImap.DeveCapturar(100, 1, new[] { "\\Trash" }));
    }

    [Fact]
    public static void MarcadorTrashSemBarraEhIgnoradoSemDiferenciarMaiusculas()
    {
        Assert.True(CapturadorImap.PossuiMarcadorLixeira(new[] { "trash" }));
        Assert.False(CapturadorImap.DeveCapturar(100, 1, new[] { "trash" }));
    }

    [Fact]
    public static void MensagemComInboxETrashEhIgnorada()
    {
        Assert.False(CapturadorImap.DeveCapturar(100, 1, new[] { "\\Inbox", "\\Trash" }));
    }

    [Fact]
    public static void MensagemNovaNaInboxSemLixeiraPodeSerCapturada()
    {
        Assert.True(CapturadorImap.DeveCapturar(100, 100, new[] { "\\Inbox" }));
        Assert.False(CapturadorImap.DeveCapturar(99, 100, new[] { "\\Inbox" }));
    }
}
