namespace CoffeeCorner
{
    /// <summary>
    /// Kontrak untuk semua objek yang bisa diinteraksi player (tombol E).
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Teks yang tampil di prompt, mis. "Nyalakan lampu".</summary>
        string Prompt { get; }

        /// <summary>Dipanggil saat player menekan tombol interaksi.</summary>
        void Interact();
    }
}
