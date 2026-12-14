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
            // Nie powoduje usunięcia żadnych plików z komputera.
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
                    TreeViewItem driveNode = new TreeViewItem();

                    // Wyświetlenie nazwy dysku.
                    driveNode.Header = drive.Name;

                    // Przechowanie ścieżki do dysku.
                    // Będzie potrzebna podczas otwierania katalogów.
                    driveNode.Tag = drive.Name;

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
    }
}