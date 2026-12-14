// Udostępnienie podstawowych klas platformy .NET.
using System;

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

            // Utworzenie obiektu przechowującego
            // ustawienia pobierania katalogów.
            EnumerationOptions options = new EnumerationOptions();

            // Pomijanie katalogów ukrytych i systemowych.
            options.AttributesToSkip =
                FileAttributes.Hidden | FileAttributes.System;

            // Pobieranie tylko bezpośrednich podkatalogów,
            // bez przeszukiwania całego drzewa katalogów.
            options.RecurseSubdirectories = false;

            // Nie ignorujemy błędów dostępu do odczytywanego katalogu.
            // Wyjątki zostaną obsłużone w MainWindow.xaml.cs.
            options.IgnoreInaccessible = false;

            // Pobranie bezpośrednich podkatalogów
            // z uwzględnieniem ustalonych opcji.
            DirectoryInfo[] availableDirectories =
                directory.GetDirectories("*", options);

            // Przejście po wszystkich pobranych katalogach.
            foreach (DirectoryInfo item in availableDirectories)
            {
                // Pominięcie dowiązań katalogów oraz elementów,
                // których nie udało się bezpiecznie sprawdzić.
                if (ShouldSkipDirectory(item))
                {
                    continue;
                }

                // Dodanie katalogu do listy.
                directories.Add(item);
            }

            // Sortowanie katalogów alfabetycznie według nazwy,
            // bez rozróżniania wielkich i małych liter.
            directories.Sort((first, second) =>
                StringComparer.CurrentCultureIgnoreCase.Compare(
                    first.Name, second.Name));

            // Zwrócenie posortowanej listy katalogów.
            return directories;
        }

        // Prywatna metoda sprawdzająca, czy katalog
        // powinien zostać pominięty podczas wyświetlania.
        private bool ShouldSkipDirectory(DirectoryInfo directory)
        {
            try
            {
                // Sprawdzenie, czy katalog posiada
                // atrybut punktu ponownej analizy.
                bool isReparsePoint =
                    (directory.Attributes &
                    FileAttributes.ReparsePoint) != 0;

                // Zwykłego katalogu nie pomijamy.
                if (!isReparsePoint)
                {
                    return false;
                }

                // Pomijamy rozpoznane dowiązania symboliczne
                // oraz punkty połączeń katalogów.
                // Nie blokujemy automatycznie wszystkich
                // elementów posiadających ReparsePoint.
                return directory.LinkTarget != null;
            }

            // Jeżeli nie można odczytać informacji
            // o katalogu, pomijamy ten element.
            catch (IOException)
            {
                return true;
            }

            // Jeżeli brakuje uprawnień do sprawdzenia
            // katalogu, również go pomijamy.
            catch (UnauthorizedAccessException)
            {
                return true;
            }
        }
    }
}