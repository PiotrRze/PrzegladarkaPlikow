// Udostępnienie klas platformy WPF,
// między innymi klasy Window.
using System.Windows;

// Udostępnienie kontrolek WPF,
// między innymi klasy TreeViewItem.
using System.Windows.Controls;

// Udostępnienie klas do obsługi dysków,
// katalogów i plików.
using System.IO;

// Udostępnienie kolekcji generycznych List<T>.
using System.Collections.Generic;

// Udostępnienie podstawowych klas platformy .NET.
using System;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Udostępnienie naszych własnych klas usługowych.
using PrzegladarkaPlikow.Services;

// Przestrzeń nazw naszego projektu.
namespace PrzegladarkaPlikow
{
    // Klasa głównego okna aplikacji.
    // Dziedziczy po klasie Window dostarczanej przez WPF.
    // Słowo partial pozwala podzielić definicję klasy
    // pomiędzy kod C# i kod generowany na podstawie XAML.
    public partial class MainWindow : Window
    {
        // Prywatne pole przechowujące obiekt klasy FileExplorer.
        // Słowo readonly zabezpiecza pole przed ponownym
        // przypisaniem po zakończeniu konstruktora.
        private readonly FileExplorer fileExplorer;

        // Znacznik informujący, że zawartość katalogu
        // nie została jeszcze wczytana.
        private readonly object loadingMarker = new object();

        // Konstruktor klasy MainWindow.
        // Jest wywoływany podczas tworzenia obiektu okna.
        public MainWindow()
        {
            // Inicjalizacja elementów interfejsu
            // zdefiniowanych w pliku MainWindow.xaml.
            InitializeComponent();

            // Utworzenie obiektu naszej klasy FileExplorer.
            fileExplorer = new FileExplorer();

            // Wywołanie metody wczytującej dyski.
            LoadDrives();
        }

        // Prywatna metoda odpowiedzialna za wyświetlanie
        // dostępnych dysków w drzewie eksploratora.
        private void LoadDrives()
        {
            // Wyczyszczenie dotychczasowych elementów drzewa.
            // Nie powoduje usunięcia plików z komputera.
            ExplorerTree.Items.Clear();

            // Próba pobrania i wyświetlenia dysków.
            try
            {
                // Pobranie listy dysków z klasy FileExplorer.
                List<DriveInfo> drives = fileExplorer.GetDrives();

                // Utworzenie głównego elementu drzewa.
                TreeViewItem computerNode = new TreeViewItem();

                // Ustawienie nazwy głównego elementu.
                computerNode.Header = "Ten komputer";

                // Automatyczne rozwinięcie głównego elementu.
                computerNode.IsExpanded = true;

                // Przejście po wszystkich wykrytych dyskach.
                foreach (DriveInfo drive in drives)
                {
                    // Utworzenie elementu reprezentującego dysk.
                    TreeViewItem driveNode =
                        CreateDirectoryNode(drive.Name, drive.Name);

                    // Dodanie dysku do głównego elementu drzewa.
                    computerNode.Items.Add(driveNode);
                }

                // Dodanie głównego elementu do eksploratora.
                ExplorerTree.Items.Add(computerNode);
            }

            // Obsługa błędu wejścia i wyjścia.
            catch (IOException)
            {
                MessageBox.Show("Nie udało się odczytać dysków.");
            }

            // Obsługa braku uprawnień dostępu.
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show("Brak uprawnień do odczytu dysków.");
            }
        }

        // Metoda tworząca element drzewa reprezentujący
        // dysk lub katalog.
        private TreeViewItem CreateDirectoryNode(
            string name, string path)
        {
            // Utworzenie nowego elementu drzewa.
            TreeViewItem node = new TreeViewItem();

            // Ustawienie nazwy widocznej dla użytkownika.
            node.Header = name;

            // Przechowanie pełnej ścieżki do katalogu.
            node.Tag = path;

            // Dodanie tymczasowego elementu,
            // aby pojawiła się strzałka rozwijania katalogu.
            node.Items.Add(loadingMarker);

            // Powiązanie zdarzenia rozwinięcia katalogu
            // z metodą obsługującą to zdarzenie.
            node.Expanded += DirectoryNode_Expanded;

            // Zwrócenie utworzonego elementu drzewa.
            return node;
        }

        // Metoda wywoływana po rozwinięciu dysku lub katalogu.
        // Async umożliwia asynchroniczne wczytywanie danych.
        private async void DirectoryNode_Expanded(
            object sender, RoutedEventArgs e)
        {
            // Sprawdzenie, czy źródłem zdarzenia
            // jest element typu TreeViewItem.
            if (sender is not TreeViewItem node)
            {
                return;
            }

            // Zapobieganie ponownej obsłudze zdarzenia
            // przez nadrzędne elementy drzewa.
            if (e.OriginalSource != node)
            {
                return;
            }

            // Oznaczenie zdarzenia jako obsłużonego.
            e.Handled = true;

            // Sprawdzenie, czy katalog oczekuje na wczytanie.
            if (node.Items.Count != 1 ||
                node.Items[0] != loadingMarker)
            {
                return;
            }

            // Pobranie ścieżki zapisanej we właściwości Tag.
            if (node.Tag is not string path)
            {
                return;
            }

            // Usunięcie tymczasowego znacznika.
            node.Items.Clear();

            // Wyświetlenie informacji podczas wczytywania.
            node.Items.Add("Wczytywanie...");

            try
            {
                // Pobranie katalogów w osobnym zadaniu,
                // aby nie blokować interfejsu graficznego.
                List<DirectoryInfo> directories =
                    await Task.Run(
                        () => fileExplorer.GetDirectories(path));

                // Usunięcie komunikatu o wczytywaniu.
                node.Items.Clear();

                // Przejście po wszystkich pobranych katalogach.
                foreach (DirectoryInfo directory in directories)
                {
                    // Utworzenie elementu reprezentującego katalog.
                    TreeViewItem directoryNode =
                        CreateDirectoryNode(
                            directory.Name,
                            directory.FullName);

                    // Dodanie katalogu do drzewa.
                    node.Items.Add(directoryNode);
                }
            }

            // Obsługa braku uprawnień do katalogu.
            catch (UnauthorizedAccessException)
            {
                RestoreDirectoryNode(node);

                MessageBox.Show(
                    "Brak uprawnień do otwarcia katalogu:\n" + path,
                    "Brak dostępu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            // Obsługa niedostępnego dysku lub katalogu.
            catch (IOException)
            {
                RestoreDirectoryNode(node);

                MessageBox.Show(
                    "Nie można odczytać katalogu:\n" + path,
                    "Błąd odczytu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // Przywrócenie elementu drzewa po błędzie,
        // aby użytkownik mógł ponowić próbę otwarcia.
        private void RestoreDirectoryNode(TreeViewItem node)
        {
            // Zwinięcie elementu drzewa.
            node.IsExpanded = false;

            // Usunięcie komunikatu o wczytywaniu.
            node.Items.Clear();

            // Przywrócenie znacznika umożliwiającego
            // ponowną próbę wczytania katalogu.
            node.Items.Add(loadingMarker);
        }
    }
}