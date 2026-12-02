/// <summary>
/// IDs de inventario del Nivel 2 (fragmentos de la nota del Dr. Voss).
/// </summary>
public static class VossNoteIds
{
    public const string Fragment1 = "voss_fragment_1";
    public const string Fragment2 = "voss_fragment_2";
    public const string Fragment3 = "voss_fragment_3";
    public const string Fragment4 = "voss_fragment_4";
    public const string IncompleteNote = "voss_note_incomplete";
    public const string CompleteNote = "voss_note_complete";
    public const string BedroomKey = "voss_bedroom_key";

    public static readonly string[] Fragments =
    {
        Fragment1,
        Fragment2,
        Fragment3,
        Fragment4
    };

    public const string FullNoteText =
        "Si estás leyendo esto, es demasiado tarde para mí pero no para ti. " +
        "Los portales no conectan habitaciones. Conectan versiones de este lugar en tiempos distintos. " +
        "Lo que ves al otro lado no es otra habitación. Es lo que esta habitación fue, o lo que será. " +
        "No crucé a otra dimensión. Crucé a otro momento. Y ahora no puedo volver porque ese momento ya no existe. " +
        "Cierra los portales. No importa cómo. Solo ciérralos antes de que lo que viene detrás de mí te encuentre a ti también.\n" +
        "— Dr. E. Voss, sin fecha, sin tiempo";
}
