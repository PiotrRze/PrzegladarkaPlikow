// Udostępnienie podstawowych elementów interfejsu WPF.
using System.Windows;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Udostępnienie naszych własnych interfejsów.
using PrzegladarkaPlikow.Interfaces;

// Przestrzeń nazw przeznaczona dla przeglądarek plików.
namespace PrzegladarkaPlikow.Viewers
{
    // Abstrakcyjna klasa bazowa wszystkich przeglądarek.
    // Implementuje interfejs IFileViewer.
    // Nie można bezpośrednio utworzyć obiektu tej klasy.
    public abstract class FileViewer : IFileViewer
    {
        // Właściwość przechowująca ścieżkę otwartego pliku.
        // Znak ? oznacza, że właściwość może mieć wartość null.
        // Publiczny getter umożliwia odczyt ścieżki.
        // Chroniony setter umożliwia zmianę wartości
        // wewnątrz tej klasy oraz klas pochodnych.
        public string? CurrentFilePath
        {
            get;
            protected set;
        }

        // Metoda abstrakcyjna odpowiedzialna za otwieranie pliku.
        // Każda konkretna klasa pochodna musi ją zaimplementować.
        // Metoda zwraca element graficzny WPF z podglądem pliku.
        public abstract Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default);

        // Metoda wirtualna odpowiedzialna za zamykanie pliku.
        // Klasy pochodne mogą nadpisać jej działanie,
        // jeżeli potrzebują dodatkowo zwolnić własne zasoby.
        public virtual void CloseFile()
        {
            // Wyczyszczenie informacji o otwartym pliku.
            // Nie powoduje usunięcia pliku z dysku.
            CurrentFilePath = null;
        }
    }
}