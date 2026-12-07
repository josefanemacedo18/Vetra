namespace Vetra.Core.Catalogo;

/// <summary>Formatos de recorte aplicados ao perfil de elevação da parede cortina embutida (o recorte na parede acompanha o perfil).</summary>
public enum FormatoVao
{
    Retangular, ArcoPleno, ArcoAbatido, Ogival, ArcoTresCentros, MeiaLua, Oculo, TopoInclinado, Empena, Trapezio, Losango, Hexagono, Octogono,
    CantosArredondados,
}

/// <summary>Trecho do contorno em coordenadas locais (u ao longo da parede a partir do início do vão, v para cima a partir da base), em mm.</summary>
/// <param name="Meio">Ponto intermediário quando o trecho é um arco (nulo = reta).</param>
public sealed record TrechoPerfil((double U, double V) Inicio, (double U, double V) Fim, (double U, double V)? Meio = null)
{
    public bool EhArco => Meio != null;
}

/// <summary>Opções dos formatos (mm). Valores fora da faixa são ajustados ao tamanho do vão.</summary>
public sealed class OpcoesFormato
{
    /// <summary>Altura do arco abatido / de três centros.</summary>
    public double Flecha { get; set; } = 300;
    /// <summary>Altura do triângulo da empena e dos chanfros do trapézio.</summary>
    public double Empena { get; set; } = 400;
    /// <summary>Diferença de altura do topo inclinado (positivo = mais alto à direita).</summary>
    public double Desnivel { get; set; } = 400;
    /// <summary>Raio dos cantos arredondados.</summary>
    public double RaioCanto { get; set; } = 150;
    /// <summary>Arredonda também os cantos de baixo.</summary>
    public bool CantosInferiores { get; set; } = true;
}

/// <summary>Contornos fechados dos formatos de vão, sempre dentro do retângulo largura × altura.</summary>
public static class FormatosVao
{
    public static string Nome(FormatoVao f) => f switch
    {
        FormatoVao.Retangular => "Retangular",
        FormatoVao.ArcoPleno => "Arco pleno (romano)",
        FormatoVao.ArcoAbatido => "Arco abatido",
        FormatoVao.Ogival => "Arco ogival (gótico)",
        FormatoVao.ArcoTresCentros => "Arco de três centros (asa de cesto)",
        FormatoVao.MeiaLua => "Meia-lua",
        FormatoVao.Oculo => "Óculo (circular)",
        FormatoVao.TopoInclinado => "Topo inclinado",
        FormatoVao.Empena => "Empena (topo triangular)",
        FormatoVao.Trapezio => "Trapézio (topo chanfrado)",
        FormatoVao.Losango => "Losango",
        FormatoVao.Hexagono => "Hexágono",
        FormatoVao.Octogono => "Octógono",
        FormatoVao.CantosArredondados => "Cantos arredondados",
        _ => f.ToString(),
    };

    /// <summary>Contorno fechado (sentido anti-horário) do formato num vão de largura <paramref name="w"/> e altura <paramref name="h"/>.</summary>
    public static List<TrechoPerfil> Contorno(FormatoVao f, double w, double h, OpcoesFormato? opcoes = null)
    {
        if (w < 50 || h < 50) throw new ArgumentException("Vão muito pequeno (mínimo 50 mm).");
        var o = opcoes ?? new OpcoesFormato();
        var t = new List<TrechoPerfil>();
        void L((double, double) a, (double, double) b) => t.Add(new TrechoPerfil(a, b));
        void A((double, double) a, (double, double) b, (double, double) m) => t.Add(new TrechoPerfil(a, b, m));
        void Poligono(params (double, double)[] p)
        {
            for (var i = 0; i < p.Length; i++) L(p[i], p[(i + 1) % p.Length]);
        }
        (double, double) NoCirculo(double cu, double cv, double r, double angGraus) =>
            (cu + r * Math.Cos(angGraus * Math.PI / 180), cv + r * Math.Sin(angGraus * Math.PI / 180));

        switch (f)
        {
            case FormatoVao.ArcoPleno:
            {
                // semicírculo no topo; se o vão for mais baixo que meia largura, vira arco abatido com a altura toda
                var r = w / 2;
                if (h <= r + 1) return Contorno(FormatoVao.ArcoAbatido, w, h, new OpcoesFormato { Flecha = h - Math.Min(h * 0.2, 50) });
                var vs = h - r;
                L((0, 0), (w, 0));
                L((w, 0), (w, vs));
                A((w, vs), (0, vs), (w / 2, h));
                L((0, vs), (0, 0));
                break;
            }
            case FormatoVao.MeiaLua:
                // base reta e arco por cima, com altura de no máximo meia largura
                L((0, 0), (w, 0));
                A((w, 0), (0, 0), (w / 2, Math.Min(w / 2, h)));
                break;
            case FormatoVao.ArcoAbatido:
            {
                var flecha = Math.Clamp(o.Flecha, 10, Math.Min(w / 2, h - 10));
                var vs = h - flecha;
                L((0, 0), (w, 0));
                L((w, 0), (w, vs));
                A((w, vs), (0, vs), (w / 2, h));
                L((0, vs), (0, 0));
                break;
            }
            case FormatoVao.Ogival:
            {
                // dois arcos de raio igual à largura com centros nas ombreiras opostas; ponta no meio do topo
                var alturaArco = w * Math.Sqrt(3) / 2;
                if (alturaArco > h - 10) return Contorno(FormatoVao.ArcoAbatido, w, h, new OpcoesFormato { Flecha = h * 0.6 });
                var vs = h - alturaArco;
                var r = w;
                L((0, 0), (w, 0));
                L((w, 0), (w, vs));
                // arco direito: centro (0, vs), de (w, vs) até (w/2, h)
                A((w, vs), (w / 2, h), NoCirculo(0, vs, r, 45));
                // arco esquerdo: centro (w, vs), de (w/2, h) até (0, vs)
                A((w / 2, h), (0, vs), NoCirculo(w, vs, r, 135));
                L((0, vs), (0, 0));
                break;
            }
            case FormatoVao.ArcoTresCentros:
            {
                // asa de cesto: dois arcos pequenos nas pontas (raio r1) e um arco grande no meio
                var flecha = Math.Clamp(o.Flecha, 20, Math.Min(w / 2 - 1, h - 10));
                var vs = h - flecha;
                var r1 = flecha * 0.6;
                // arco central tangente: centro em (w/2, vc) com raio R tal que passa por (w/2, h) e é tangente aos pequenos
                // (aproximação geométrica clássica: pontos de concordância a 45°)
                var a1 = (w - r1 + r1 * Math.Cos(Math.PI / 4), vs + r1 * Math.Sin(Math.PI / 4));
                var a2 = (r1 - r1 * Math.Cos(Math.PI / 4), vs + r1 * Math.Sin(Math.PI / 4));
                L((0, 0), (w, 0));
                L((w, 0), (w, vs));
                A((w, vs), a1, NoCirculo(w - r1, vs, r1, 22.5));
                A(a1, a2, (w / 2, h));
                A(a2, (0, vs), NoCirculo(r1, vs, r1, 157.5));
                L((0, vs), (0, 0));
                break;
            }
            case FormatoVao.Oculo:
            {
                // círculo inscrito no menor lado, centrado
                var r = Math.Min(w, h) / 2;
                var (cu, cv) = (w / 2, h / 2);
                A((cu - r, cv), (cu + r, cv), (cu, cv - r));
                A((cu + r, cv), (cu - r, cv), (cu, cv + r));
                break;
            }
            case FormatoVao.TopoInclinado:
            {
                var d = Math.Clamp(Math.Abs(o.Desnivel), 10, h - 10);
                if (o.Desnivel >= 0) Poligono((0, 0), (w, 0), (w, h), (0, h - d));
                else Poligono((0, 0), (w, 0), (w, h - d), (0, h));
                break;
            }
            case FormatoVao.Empena:
            {
                var e = Math.Clamp(o.Empena, 10, h - 10);
                Poligono((0, 0), (w, 0), (w, h - e), (w / 2, h), (0, h - e));
                break;
            }
            case FormatoVao.Trapezio:
            {
                var e = Math.Clamp(o.Empena, 10, Math.Min(h - 10, w / 2 - 10));
                Poligono((0, 0), (w, 0), (w, h - e), (w - e, h), (e, h), (0, h - e));
                break;
            }
            case FormatoVao.Losango:
                Poligono((w / 2, 0), (w, h / 2), (w / 2, h), (0, h / 2));
                break;
            case FormatoVao.Hexagono:
            {
                var c = w / 4;
                Poligono((c, 0), (w - c, 0), (w, h / 2), (w - c, h), (c, h), (0, h / 2));
                break;
            }
            case FormatoVao.Octogono:
            {
                // octógono regular no menor lado: corte de canto = lado / (2 + √2)
                var c = Math.Min(w, h) / (2 + Math.Sqrt(2));
                Poligono((c, 0), (w - c, 0), (w, c), (w, h - c), (w - c, h), (c, h), (0, h - c), (0, c));
                break;
            }
            case FormatoVao.CantosArredondados:
            {
                var r = Math.Clamp(o.RaioCanto, 5, Math.Min(w, h) / 2 - 1);
                var k = Math.Cos(Math.PI / 4);
                var rb = o.CantosInferiores ? r : 0;
                if (rb > 0)
                {
                    L((rb, 0), (w - rb, 0));
                    A((w - rb, 0), (w, rb), (w - rb + rb * k, rb - rb * k));
                }
                else L((0, 0), (w, 0));
                L((w, rb), (w, h - r));
                A((w, h - r), (w - r, h), (w - r + r * k, h - r + r * k));
                L((w - r, h), (r, h));
                A((r, h), (0, h - r), (r - r * k, h - r + r * k));
                L((0, h - r), (0, rb));
                if (rb > 0) A((0, rb), (rb, 0), (rb - rb * k, rb - rb * k));
                break;
            }
            default:
                Poligono((0, 0), (w, 0), (w, h), (0, h));
                break;
        }
        return t;
    }

    /// <summary>Pontos do contorno com arcos amostrados (para prévia e verificação).</summary>
    public static List<(double U, double V)> Amostrar(IReadOnlyList<TrechoPerfil> trechos, int passos = 24)
    {
        var r = new List<(double, double)>();
        foreach (var t in trechos)
        {
            r.Add(t.Inicio);
            if (t.Meio is not { } m) continue;
            var (cx, cy, raio) = Circulo(t.Inicio, m, t.Fim);
            double Ang((double U, double V) p) => Math.Atan2(p.V - cy, p.U - cx);
            var a0 = Ang(t.Inicio);
            var am = Ang(m);
            var a1 = Ang(t.Fim);
            double Norm(double a) { while (a < 0) a += 2 * Math.PI; while (a >= 2 * Math.PI) a -= 2 * Math.PI; return a; }
            var ccw = Norm(a1 - a0);
            var varre = Norm(am - a0) <= ccw ? ccw : ccw - 2 * Math.PI;
            for (var i = 1; i < passos; i++)
            {
                var a = a0 + varre * i / passos;
                r.Add((cx + raio * Math.Cos(a), cy + raio * Math.Sin(a)));
            }
        }
        return r;
    }

    /// <summary>Círculo por três pontos (centro e raio).</summary>
    public static (double X, double Y, double R) Circulo((double U, double V) a, (double U, double V) b, (double U, double V) c)
    {
        var d = 2 * (a.U * (b.V - c.V) + b.U * (c.V - a.V) + c.U * (a.V - b.V));
        if (Math.Abs(d) < 1e-9) throw new ArgumentException("Pontos colineares: não há arco.");
        var a2 = a.U * a.U + a.V * a.V;
        var b2 = b.U * b.U + b.V * b.V;
        var c2 = c.U * c.U + c.V * c.V;
        var x = (a2 * (b.V - c.V) + b2 * (c.V - a.V) + c2 * (a.V - b.V)) / d;
        var y = (a2 * (c.U - b.U) + b2 * (a.U - c.U) + c2 * (b.U - a.U)) / d;
        return (x, y, Math.Sqrt((a.U - x) * (a.U - x) + (a.V - y) * (a.V - y)));
    }
}
