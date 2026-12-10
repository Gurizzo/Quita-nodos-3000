using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using QuitaNodos3000.Nucleo;

namespace QuitaNodos3000.App;

public abstract class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Avisar([CallerMemberName] string? propiedad = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propiedad));

    protected bool Cambiar<T>(ref T campo, T valor, [CallerMemberName] string? propiedad = null)
    {
        if (EqualityComparer<T>.Default.Equals(campo, valor)) return false;
        campo = valor;
        Avisar(propiedad);
        return true;
    }
}

/// <summary>Un perfil mientras se edita en la ventana.</summary>
public sealed class PerfilVista : Observable
{
    private string nombre;
    private string carpetaEntrada;
    private string carpetaSalida;
    private bool activo;
    private ModoProceso modo;
    private double? minutos;

    public PerfilVista(Perfil perfil)
    {
        Id = perfil.Id;
        nombre = perfil.Nombre;
        carpetaEntrada = perfil.CarpetaEntrada;
        carpetaSalida = perfil.CarpetaSalida;
        activo = perfil.Activo;
        modo = perfil.Modo;
        minutos = perfil.Minutos;
        XPaths = new ObservableCollection<string>(perfil.XPaths);
        XPaths.CollectionChanged += (_, _) => Modificado();
    }

    /// <summary>Se dispara con cualquier cambio (para marcar "cambios sin guardar").</summary>
    public event Action? AlModificar;

    public string Id { get; }
    public ObservableCollection<string> XPaths { get; }

    public string Nombre { get => nombre; set { if (Cambiar(ref nombre, value)) Modificado(); } }
    public string CarpetaEntrada { get => carpetaEntrada; set { if (Cambiar(ref carpetaEntrada, value)) Modificado(); } }
    public string CarpetaSalida { get => carpetaSalida; set { if (Cambiar(ref carpetaSalida, value)) Modificado(); } }
    public bool Activo { get => activo; set { if (Cambiar(ref activo, value)) Modificado(); } }

    public bool ModoEvento
    {
        get => modo == ModoProceso.AlLlegarArchivo;
        set { if (value && Cambiar(ref modo, ModoProceso.AlLlegarArchivo, nameof(Modo))) { Avisar(nameof(ModoMinutos)); Avisar(); Modificado(); } }
    }

    public bool ModoMinutos
    {
        get => modo == ModoProceso.CadaNMinutos;
        set { if (value && Cambiar(ref modo, ModoProceso.CadaNMinutos, nameof(Modo))) { Avisar(nameof(ModoEvento)); Avisar(); Modificado(); } }
    }

    public ModoProceso Modo => modo;

    public double? Minutos { get => minutos; set { if (Cambiar(ref minutos, value)) Modificado(); } }

    public string Resumen
    {
        get
        {
            if (!activo) return "Desactivado";
            var cuando = modo == ModoProceso.AlLlegarArchivo ? "Al llegar un archivo" : $"Cada {minutos ?? 0:0} min";
            return $"{cuando} · {XPaths.Count} nodo(s)";
        }
    }

    private void Modificado()
    {
        Avisar(nameof(Resumen));
        AlModificar?.Invoke();
    }

    public override string ToString() => nombre;

    public Perfil APerfil() => new()
    {
        Id = Id,
        Nombre = nombre.Trim(),
        CarpetaEntrada = carpetaEntrada.Trim(),
        CarpetaSalida = carpetaSalida.Trim(),
        XPaths = [.. XPaths],
        Activo = activo,
        Modo = modo,
        Minutos = (int)Math.Round(minutos ?? 0),
    };
}

/// <summary>Un nodo del árbol del XML de ejemplo, con su casilla.</summary>
public sealed class NodoVista : Observable
{
    private readonly Action<NodoVista, bool> alMarcar;
    private bool estaMarcado;

    public NodoVista(NodoArbol nodo, Action<NodoVista, bool> alMarcar, bool esRaiz = false)
    {
        this.alMarcar = alMarcar;
        Nombre = nodo.Nombre;
        XPath = nodo.XPath;
        EsRaiz = esRaiz;
        var partes = new List<string>();
        if (nodo.Cantidad > 1) partes.Add($"×{nodo.Cantidad}");
        if (nodo.Ejemplo is not null) partes.Add($"\"{nodo.Ejemplo}\"");
        Detalle = string.Join("  ", partes);
        Hijos = nodo.Hijos.Select(h => new NodoVista(h, alMarcar)).ToList();
    }

    public string Nombre { get; }
    public string XPath { get; }
    public string Detalle { get; }
    /// <summary>La raíz no se puede quitar (el resultado dejaría de ser un XML).</summary>
    public bool EsRaiz { get; }
    public List<NodoVista> Hijos { get; }

    public override string ToString() => Nombre;

    public bool EstaMarcado
    {
        get => estaMarcado;
        set
        {
            if (Cambiar(ref estaMarcado, value)) alMarcar(this, value);
        }
    }

    /// <summary>Actualiza la casilla sin avisar (cuando cambia la lista de XPath por otro lado).</summary>
    public void Sincronizar(ICollection<string> xpaths)
    {
        if (estaMarcado != xpaths.Contains(XPath))
        {
            estaMarcado = !estaMarcado;
            Avisar(nameof(EstaMarcado));
        }
        foreach (var hijo in Hijos) hijo.Sincronizar(xpaths);
    }
}
