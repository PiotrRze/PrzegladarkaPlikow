// Udostępnienie klas platformy WPF,
// między innymi klasy Window.
using System.Windows;

// Udostępnienie kontrolek WPF,
// między innymi klasy TreeViewItem.
using System.Windows.Controls;

// Udostępnienie mechanizmów obsługi kolorów i czcionek.
using System.Windows.Media;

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

// Udostępnienie naszych własnych modeli danych.
using PrzegladarkaPlikow.Models;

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

        // Kody znaków ikon systemowych Windows.
        private const string ComputerIcon = "\uE977";
        private const string DriveIcon = "\uEDA2";
        private const string FolderIcon = "\uE8B7";

        // Numer aktualnego żądania wczytania plików.
        // Zapobiega wyświetlaniu wyników poprzedniego katalogu,
        // gdy użytkownik szybko zmienia zaznaczenie.
        private long fileLoadRequestId = 0;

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

            // Powiązanie zdarzenia wyboru elementu drzewa
            // z metodą odpowiedzialną za wczytywanie plików.
            ExplorerTree.SelectedItemChanged +=
                ExplorerTree_SelectedItemChanged;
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

                // Ustawienie nazwy i ikony głównego elementu.
                computerNode.Header = CreateNodeHeader(
                    "Ten komputer",
                    ComputerIcon,
                    Brushes.LightSkyBlue);

                // Ustawienie tekstu do wyszukiwania
                // elementu za pomocą klawiatury.
                TextSearch.SetText(computerNode, "Ten komputer");

                // Automatyczne rozwinięcie głównego elementu.
                computerNode.IsExpanded = true;

                // Przejście po wszystkich wykrytych dyskach.
                foreach (DriveInfo drive in drives)
                {
                    // Utworzenie elementu reprezentującego dysk.
                    // Parametr true oznacza, że jest to dysk.
                    TreeViewItem driveNode =
                        CreateDirectoryNode(
                            drive.Name,
                            drive.Name,
                            true);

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

        // Metoda tworząca nagłówek elementu drzewa.
        // Nagłówek składa się z ikony oraz tekstu.
        private StackPanel CreateNodeHeader(
            string name, string iconCode, Brush iconColor)
        {
            // Utworzenie kontenera przechowującego ikonę i tekst.
            StackPanel panel = new StackPanel();

            // Ustawienie elementów obok siebie.
            panel.Orientation = Orientation.Horizontal;

            // Utworzenie kontrolki wyświetlającej ikonę.
            TextBlock icon = new TextBlock();

            // Ustawienie systemowej czcionki ikon Windows.
            icon.FontFamily = new FontFamily("Segoe MDL2 Assets");

            // Ustawienie kodu wybranej ikony.
            icon.Text = iconCode;

            // Ustawienie rozmiaru ikony.
            icon.FontSize = 16;

            // Ustawienie koloru ikony.
            icon.Foreground = iconColor;

            // Ustawienie odstępu pomiędzy ikoną a tekstem.
            icon.Margin = new Thickness(0, 0, 7, 0);

            // Ustawienie wyrównania ikony w pionie.
            icon.VerticalAlignment = VerticalAlignment.Center;

            // Utworzenie kontrolki wyświetlającej nazwę.
            TextBlock text = new TextBlock();

            // Przypisanie nazwy elementu.
            text.Text = name;

            // Ustawienie wyrównania tekstu w pionie.
            text.VerticalAlignment = VerticalAlignment.Center;

            // Dodanie ikony do kontenera.
            panel.Children.Add(icon);

            // Dodanie tekstu do kontenera.
            panel.Children.Add(text);

            // Zwrócenie gotowego nagłówka.
            return panel;
        }

        // Metoda tworząca element drzewa reprezentujący
        // dysk lub katalog.
        // Parametr isDrive określa rodzaj elementu.
        // Domyślna wartość false oznacza zwykły katalog.
        private TreeViewItem CreateDirectoryNode(
            string name, string path, bool isDrive = false)
        {
            // Utworzenie nowego elementu drzewa.
            TreeViewItem node = new TreeViewItem();

            // Sprawdzenie, czy element jest dyskiem.
            if (isDrive)
            {
                // Ustawienie nazwy oraz szarej ikony dysku.
                node.Header = CreateNodeHeader(
                    name,
                    DriveIcon,
                    Brushes.LightGray);
            }
            else
            {
                // Ustawienie nazwy oraz żółtej ikony katalogu.
                node.Header = CreateNodeHeader(
                    name,
                    FolderIcon,
                    Brushes.Gold);
            }

            // Ustawienie tekstu do wyszukiwania
            // elementu za pomocą klawiatury.
            TextSearch.SetText(node, name);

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
            // Sprawdzenie, czy element jest typu TreeViewItem.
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

        // NOWA METODA.
        // Obsługa zdarzenia zmiany zaznaczonego
        // elementu w drzewie eksploratora.
        private async void ExplorerTree_SelectedItemChanged(
            object sender,
            RoutedPropertyChangedEventArgs<object> e)
        {
            // Zwiększenie numeru żądania wczytania plików.
            fileLoadRequestId++;

            // Zapamiętanie numeru bieżącego żądania.
            long currentRequestId = fileLoadRequestId;

            // Wyczyszczenie poprzedniej listy plików.
            // Nie usuwa żadnych plików z dysku.
            FilesList.ItemsSource = null;

            // Sprawdzenie, czy wybrano element drzewa.
            if (e.NewValue is not TreeViewItem selectedNode)
            {
                return;
            }

            // Pobranie pełnej ścieżki wybranego katalogu.
            // Element "Ten komputer" nie posiada ścieżki,
            // dlatego w jego przypadku kończymy metodę.
            if (selectedNode.Tag is not string path)
            {
                return;
            }

            try
            {
                // Asynchroniczne pobranie listy plików
                // znajdujących się w wybranym katalogu.
                List<FileInformation> files =
                    await Task.Run(
                        () => fileExplorer.GetFiles(path));

                // Sprawdzenie, czy użytkownik nie wybrał
                // w międzyczasie innego katalogu.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                // Powiązanie pobranej kolekcji obiektów
                // z kontrolką ListView.
                FilesList.ItemsSource = files;
            }

            // Obsługa braku uprawnień do odczytu plików.
            catch (UnauthorizedAccessException)
            {
                // Nie wyświetlamy błędów dotyczących
                // wcześniej wybranego katalogu.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                MessageBox.Show(
                    "Brak uprawnień do odczytu plików:\n" + path,
                    "Brak dostępu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }

            // Obsługa niedostępnych katalogów i błędów odczytu.
            catch (IOException)
            {
                // Sprawdzenie aktualności żądania.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                MessageBox.Show(
                    "Nie można odczytać plików:\n" + path,
                    "Błąd odczytu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }
    }
}