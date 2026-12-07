using Vetra.Core.Modelo;
using static Vetra.Core.Expressoes.Expressao;

namespace Vetra.Core.Construcao;

/// <summary>Tipos de painel/folha usados pelos geradores.</summary>
public enum TipoFolha
{
    Fixo, Correr, Giro, MaximAr, Basculante, PivoHorizontal, PivoVertical, OsciloBatente, Guilhotina, Veneziana,
}

public enum Dobradica { Esquerda, Direita }

/// <summary>Retângulo de trabalho (nomes de planos) no plano XZ.</summary>
public readonly record struct RetXZ(string X0, string X1, string Z0, string Z1);

/// <summary>Peças geométricas reutilizáveis (montadas sempre a partir de planos paramétricos).</summary>
public static class Pecas
{
    public static EstiloForma Est(SubcategoriaVetra sub, string? material, string? visivel = null, bool ocultarPlanta = false, bool fino = false) =>
        new(sub, material, visivel, false, ocultarPlanta, fino);

    /// <summary>Anel retangular (moldura) no plano XZ extrudado em Y, com largura de face <paramref name="face"/>.</summary>
    public static RetXZ AnelXZ(this ReceitaBuilder b, string nome, RetXZ r, string face, string y0, string y1, EstiloForma est)
    {
        var i = Interno(b, r, face);
        b.Extrusao(nome, Eixo.Y, y0, y1, Contorno.Retangulo(r.X0, r.X1, r.Z0, r.Z1), est, Contorno.Retangulo(i.X0, i.X1, i.Z0, i.Z1));
        return i;
    }

    public static RetXZ Interno(ReceitaBuilder b, RetXZ r, string face) =>
        new(b.X(r.X0, face), b.X(r.X1, Neg(face)), b.Z(r.Z0, face), b.Z(r.Z1, Neg(face)));

    public static void CaixaXZ(this ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, EstiloForma est) =>
        b.Caixa(nome, Eixo.Y, (r.X0, r.X1), (y0, y1), (r.Z0, r.Z1), est);

    /// <summary>Vidro centrado entre <paramref name="y0"/> e o plano a <paramref name="profundidade"/> dele.</summary>
    public static void Vidro(this ReceitaBuilder b, string nome, RetXZ r, string y0, string profundidade, string espessura, string material, string? vis,
        bool ocultarPlanta = false, string? materialBaguete = null)
    {
        var yv0 = b.Y(y0, Div(Sub(profundidade, espessura), "2"));
        var yv1 = b.Y(yv0, espessura);
        b.CaixaXZ(nome, r, yv0, yv1, Est(SubcategoriaVetra.Vidro, material, vis, ocultarPlanta));
        // baguete: moldura fina de 12 mm que prende o vidro pelo lado interno (nível de detalhe alto)
        if (materialBaguete != null)
            b.AnelXZ(nome + " baguete", r, "12mm", y0, yv0, Est(SubcategoriaVetra.Folha, materialBaguete, vis, ocultarPlanta, fino: true));
    }

    /// <summary>Barras de divisão de vidro (montantes e travessas), com quantidade paramétrica.</summary>
    public static void Divisoes(this ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, string barra,
        string qtdV, string qtdH, int max, string material, string? vis, bool ocultarPlanta = false)
    {
        for (var i = 1; i <= max; i++)
        {
            var visV = E(vis, $"{qtdV} > {i - 1}");
            var cx = b.X(r.X0, Sub(Canonica($"({b.Dist(r.X0, r.X1)}) * {i} / ({qtdV} + 1)"), Div(barra, "2")));
            b.Caixa($"{nome} vertical {i}", Eixo.Y, (cx, b.X(cx, barra)), (y0, y1), (r.Z0, r.Z1), Est(SubcategoriaVetra.Moldura, material, visV, ocultarPlanta));
            var visH = E(vis, $"{qtdH} > {i - 1}");
            var cz = b.Z(r.Z0, Sub(Canonica($"({b.Dist(r.Z0, r.Z1)}) * {i} / ({qtdH} + 1)"), Div(barra, "2")));
            b.Caixa($"{nome} horizontal {i}", Eixo.Y, (r.X0, r.X1), (y0, y1), (cz, b.Z(cz, barra)), Est(SubcategoriaVetra.Moldura, material, visH, ocultarPlanta));
        }
    }

    /// <summary>Lâminas horizontais (veneziana) com quantidade paramétrica.</summary>
    public static void Laminas(this ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, string qtd, int max, string espessura,
        string material, string? vis, SubcategoriaVetra sub = SubcategoriaVetra.Painel, bool ocultarPlanta = false)
    {
        for (var i = 1; i <= max; i++)
        {
            var z = b.Z(r.Z0, Sub(Canonica($"({b.Dist(r.Z0, r.Z1)}) * {i} / ({qtd} + 1)"), Div(espessura, "2")));
            b.Caixa($"{nome} {i}", Eixo.Y, (r.X0, r.X1), (y0, y1), (z, b.Z(z, espessura)), Est(sub, material, E(vis, $"{qtd} > {i - 1}"), ocultarPlanta));
        }
    }

    /// <summary>Barras verticais (grade de proteção, portões) com quantidade paramétrica.</summary>
    public static void Barras(this ReceitaBuilder b, string nome, RetXZ r, string y0, string y1, string qtd, int max, string largura,
        string material, string? vis, bool ocultarPlanta = false)
    {
        for (var i = 1; i <= max; i++)
        {
            var x = b.X(r.X0, Sub(Canonica($"({b.Dist(r.X0, r.X1)}) * {i} / ({qtd} + 1)"), Div(largura, "2")));
            b.Caixa($"{nome} {i}", Eixo.Y, (x, b.X(x, largura)), (y0, y1), (r.Z0, r.Z1), Est(SubcategoriaVetra.Acessorio, material, E(vis, $"{qtd} > {i - 1}"), ocultarPlanta));
        }
    }

    // ------------------------------------------------------------------ símbolos

    /// <summary>
    /// Linhas de abertura em elevação (vista de quem está do lado para onde a folha abre). Convenção usada em tudo:
    /// as linhas se encontram no lado das dobradiças/eixo — à esquerda ou à direita = giro; em cima = maxim-ar;
    /// embaixo = basculante; linha cheia no meio = eixo do pivô; seta = sentido de correr ou subir.
    /// </summary>
    public static void SimboloAbertura(this ReceitaBuilder b, string nome, RetXZ r, TipoFolha tipo, Dobradica dob, string? vis)
    {
        string xm() => b.Meio(Eixo.X, r.X0, r.X1);
        string zm() => b.Meio(Eixo.Z, r.Z0, r.Z1);
        switch (tipo)
        {
            case TipoFolha.Giro:
                if (dob == Dobradica.Esquerda)
                    b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(r.X1, r.Z1).Linha(r.X0, zm()).Linha(r.X1, r.Z0), vis);
                else
                    b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(r.X0, r.Z1).Linha(r.X1, zm()).Linha(r.X0, r.Z0), vis);
                break;
            case TipoFolha.MaximAr:
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(r.X0, r.Z0).Linha(xm(), r.Z1).Linha(r.X1, r.Z0), vis);
                break;
            case TipoFolha.Basculante:
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(r.X0, r.Z1).Linha(xm(), r.Z0).Linha(r.X1, r.Z1), vis);
                break;
            case TipoFolha.OsciloBatente:
            {
                // giro: "V" com o vértice nas dobradiças; tombar (oscilo): "V" pequeno no centro da base, vértice no eixo inferior.
                // Os dois "V" grandes sobrepostos formavam um "X" difícil de ler.
                b.SimboloAbertura(nome + " giro", r, TipoFolha.Giro, dob, vis);
                var xa = b.Fracao(Eixo.X, r.X0, r.X1, 3, 8);
                var xb = b.Fracao(Eixo.X, r.X0, r.X1, 5, 8);
                var za = b.Fracao(Eixo.Z, r.Z0, r.Z1, 1, 5);
                b.Simbolo(nome + " oscilo", VistaSimbolo.Elevacao, Contorno.Em(xa, za).Linha(xm(), r.Z0).Linha(xb, za), vis);
                break;
            }
            case TipoFolha.PivoHorizontal:
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(r.X0, zm()).Linha(r.X1, zm()), vis);
                b.Simbolo(nome + " abertura", VistaSimbolo.Elevacao, Contorno.Em(r.X0, r.Z0).Linha(xm(), zm()).Linha(r.X1, r.Z0), vis);
                break;
            case TipoFolha.PivoVertical:
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(xm(), r.Z0).Linha(xm(), r.Z1), vis);
                b.Simbolo(nome + " abertura", VistaSimbolo.Elevacao, Contorno.Em(r.X1, r.Z0).Linha(xm(), zm()).Linha(r.X1, r.Z1), vis);
                break;
            case TipoFolha.Correr:
            {
                var xa = b.Fracao(Eixo.X, r.X0, r.X1, 1, 5);
                var xb = b.Fracao(Eixo.X, r.X0, r.X1, 4, 5);
                var xc = b.Fracao(Eixo.X, r.X0, r.X1, 7, 10);
                var z = zm();
                var za = b.Fracao(Eixo.Z, r.Z0, r.Z1, 2, 5);
                var zb = b.Fracao(Eixo.Z, r.Z0, r.Z1, 3, 5);
                var (ponta, base_) = dob == Dobradica.Esquerda ? (xa, b.Fracao(Eixo.X, r.X0, r.X1, 3, 10)) : (xb, xc);
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(xa, z).Linha(xb, z), vis);
                b.Simbolo(nome + " seta", VistaSimbolo.Elevacao, Contorno.Em(base_, za).Linha(ponta, z).Linha(base_, zb), vis);
                break;
            }
            case TipoFolha.Guilhotina:
            {
                var x = xm();
                var za = b.Fracao(Eixo.Z, r.Z0, r.Z1, 1, 5);
                var zb = b.Fracao(Eixo.Z, r.Z0, r.Z1, 4, 5);
                var zc = b.Fracao(Eixo.Z, r.Z0, r.Z1, 7, 10);
                b.Simbolo(nome, VistaSimbolo.Elevacao, Contorno.Em(x, za).Linha(x, zb), vis);
                b.Simbolo(nome + " seta", VistaSimbolo.Elevacao,
                    Contorno.Em(b.Fracao(Eixo.X, r.X0, r.X1, 2, 5), zc).Linha(x, zb).Linha(b.Fracao(Eixo.X, r.X0, r.X1, 3, 5), zc), vis);
                break;
            }
        }
    }

    /// <summary>Giro de folha em planta: folha aberta a 90° e arco de abertura.</summary>
    public static void SimboloGiroPlanta(this ReceitaBuilder b, string nome, string xDobradica, string xPonta, string yFace, bool paraNegativo, string? vis)
    {
        var largura = b.Dist(xDobradica, xPonta);
        // raio = módulo da largura da folha (o sinal depende do lado da dobradiça)
        var r = b.AvaliarPadrao().Comprimento(largura) < 0 ? Neg(largura) : largura;
        var yAberto = b.Y(yFace, paraNegativo ? Neg(r) : r);
        b.Simbolo(nome + " folha", VistaSimbolo.Planta, Contorno.Em(xDobradica, yFace).Linha(xDobradica, yAberto), vis);
        var c = Contorno.Em(xDobradica, yAberto);
        b.ArcoPeloCentro(c, new Vertice(xDobradica, yAberto), new Vertice(xPonta, yFace), new Vertice(xDobradica, yFace), r);
        b.Simbolo(nome + " arco", VistaSimbolo.Planta, c, vis);
    }
}
