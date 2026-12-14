// Udostępnienie klas do obsługi dysków,
// katalogów i plików.
using System.IO;

// Udostępnienie kolekcji, między innymi List<T>.
using System.Collections.Generic;

// Przestrzeń nazw przeznaczona dla usług programu.
namespace PrzegladarkaPlikow.Services
{
    // Klasa odpowiedzialna za eksplorację
    // dysków, katalogów i plików.
    public class FileExplorer
    {
        // Metoda zwracająca listę wykrytych dysków.
        public List<DriveInfo> GetDrives()
        {
            // Utworzenie pustej listy dysków.
            List<DriveInfo> drives = new List<DriveInfo>();

            // Pobranie wszystkich dysków logicznych
            // dostępnych w systemie Windows.
            DriveInfo[] availableDrives = DriveInfo.GetDrives();

            // Przejście po wszystkich wykrytych dyskach.
            foreach (DriveInfo drive in availableDrives)
            {
                // Dodanie dysku do listy.
                drives.Add(drive);
            }

            // Zwrócenie listy wykrytych dysków.
            return drives;
        }

        // Metoda zwracająca listę podkatalogów
        // znajdujących się we wskazanej lokalizacji.
        public List<DirectoryInfo> GetDirectories(string path)
        {
            // Utworzenie pustej listy katalogów.
            List<DirectoryInfo> directories =
                new List<DirectoryInfo>();

            // Utworzenie obiektu reprezentującego
            // katalog o podanej ścieżce.
            DirectoryInfo directory = new DirectoryInfo(path);

            // Pobranie bezpośrednich podkatalogów.
            DirectoryInfo[] availableDirectories =
                directory.GetDirectories();

            // Przejście po wszystkich pobranych katalogach.
            foreach (DirectoryInfo item in availableDirectories)
            {
                // Dodanie katalogu do listy.
                directories.Add(item);
            }

            // Zwrócenie listy katalogów.
            return directories;
        }
    }
}