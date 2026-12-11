using PasswordHashApi.Passwords;

namespace PasswordHashApi.Tests;

public class PasswordHasherTests
{
    private const string PrefixoEsperado = "$argon2id$v=19$m=65536,t=3,p=1$";

    [Fact]
    public void Hash_UsaPrefixoArgon2idEsperado()
    {
        var hash = PasswordHasher.Hash("exemplo-de-senha");

        Assert.StartsWith(PrefixoEsperado, hash);
    }

    [Fact]
    public void Hash_TemSeisSegmentosComSalt16EHash32SemPadding()
    {
        var hash = PasswordHasher.Hash("exemplo-de-senha");

        var segmentos = hash.Split('$');
        Assert.Equal(6, segmentos.Length);

        var partes = PhcHash.Parse(hash);
        Assert.Equal("argon2id", partes.Algorithm);
        Assert.Equal(19, partes.Version);
        Assert.Equal(65536, partes.MemorySize);
        Assert.Equal(3, partes.Iterations);
        Assert.Equal(1, partes.Parallelism);
        Assert.Equal(16, partes.Salt.Length);
        Assert.Equal(32, partes.Hash.Length);

        Assert.DoesNotContain("=", segmentos[4]);
        Assert.DoesNotContain("=", segmentos[5]);
    }

    [Fact]
    public void Hash_MesmaSenhaProduzHashesDiferentes()
    {
        var primeiro = PasswordHasher.Hash("exemplo-de-senha");
        var segundo = PasswordHasher.Hash("exemplo-de-senha");

        Assert.NotEqual(primeiro, segundo);
    }

    [Fact]
    public void Hash_VerificaSenhaOriginal()
    {
        var hash = PasswordHasher.Hash("exemplo-de-senha");

        Assert.True(PhcHash.Verify(hash, "exemplo-de-senha"));
    }

    [Fact]
    public void Hash_RejeitaSenhaDiferente()
    {
        var hash = PasswordHasher.Hash("exemplo-de-senha");

        Assert.False(PhcHash.Verify(hash, "senha-diferente"));
    }

    [Fact]
    public void Hash_NullLancaArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => PasswordHasher.Hash(null!));
    }
}
