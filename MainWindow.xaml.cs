// Udostępnienie podstawowych elementów WPF.
using System.Windows;

// Udostępnienie kontrolek interfejsu graficznego.
using System.Windows.Controls;

// Udostępnienie kolorów i czcionek.
using System.Windows.Media;

// Udostępnienie mechanizmów obsługi plików i katalogów.
using System.IO;

// Udostępnienie kolekcji, między innymi List.
using System.Collections.Generic;

// Udostępnienie podstawowych klas platformy .NET.
using System;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Udostępnienie własnych usług programu.
using PrzegladarkaPlikow.Services;

// Udostępnienie własnych modeli danych.
using PrzegladarkaPlikow.Models;

// Udostępnienie własnych interfejsów.
using PrzegladarkaPlikow.Interfaces;

// Główna przestrzeń nazw programu.
namespace PrzegladarkaPlikow
{
    // Klasa odpowiedzialna za obsługę głównego okna aplikacji.
    // Dziedziczy po klasie Window należącej do WPF.
    public partial class MainWindow : Window
    {
        // Obiekt odpowiedzialny za odczytywanie
        // dysków, katalogów i plików.
        private readonly FileExplorer fileExplorer;

        // Obiekt oznaczający katalog,
        // którego zawartość nie została jeszcze wczytana.
        private readonly object loadingMarker = new object();

        // Kody ikon pochodzących z czcionki Segoe MDL2 Assets.
        private const string ComputerIcon = "\uE977";
        private const string DriveIcon = "\uEDA2";
        private const string FolderIcon = "\uE8B7";

        // Identyfikator aktualnego żądania wczytania listy plików.
        // Zapobiega wyświetleniu wyników poprzedniego katalogu.
        private long fileLoadRequestId = 0;

        // NOWE POLE.
        // Fabryka odpowiedzialna za tworzenie
        // odpowiednich przeglądarek plików.
        private readonly FileViewerFactory fileViewerFactory;

        // NOWE POLE.
        // Referencja do aktualnie używanej przeglądarki.
        // Typ interfejsu umożliwia zastosowanie polimorfizmu.
        private IFileViewer? currentViewer;

        // NOWE POLE.
        // Obiekt umożliwiający anulowanie
        // aktualnie wczytywanego podglądu.
        private CancellationTokenSource? previewCancellation;

        // NOWE POLE.
        // Przechowuje domyślną zawartość panelu podglądu.
        private readonly object? defaultPreviewContent;

        // Konstruktor głównego okna aplikacji.
        public MainWindow()
        {
            // Inicjalizacja kontrolek z pliku MainWindow.xaml.
            InitializeComponent();

            // Utworzenie obiektu obsługującego system plików.
            fileExplorer = new FileExplorer();

            // Utworzenie fabryki przeglądarek.
            fileViewerFactory = new FileViewerFactory();

            // Zapamiętanie domyślnej zawartości panelu.
            defaultPreviewContent = PreviewContent.Content;

            // Wczytanie dostępnych dysków.
            LoadDrives();

            // Podłączenie zdarzenia zmiany wybranego katalogu.
            ExplorerTree.SelectedItemChanged +=
                ExplorerTree_SelectedItemChanged;

            // NOWE ZDARZENIE.
            // Podłączenie zdarzenia zmiany wybranego pliku.
            FilesList.SelectionChanged +=
                FilesList_SelectionChanged;
        }

        // Metoda odpowiedzialna za wczytanie dostępnych dysków.
        private void LoadDrives()
        {
            // Wyczyszczenie aktualnego drzewa katalogów.
            ExplorerTree.Items.Clear();

            try
            {
                // Pobranie listy dostępnych dysków.
                List<DriveInfo> drives = fileExplorer.GetDrives();

                // Utworzenie głównego elementu drzewa.
                TreeViewItem computerNode = new TreeViewItem();

                // Ustawienie nazwy i ikony głównego elementu.
                computerNode.Header = CreateNodeHeader(
                    "Ten komputer",
                    ComputerIcon,
                    Brushes.LightSkyBlue);

                // Ustawienie tekstu wykorzystywanego
                // podczas wyszukiwania elementów drzewa.
                TextSearch.SetText(computerNode, "Ten komputer");

                // Automatyczne rozwinięcie głównego elementu.
                computerNode.IsExpanded = true;

                // Dodanie wszystkich dostępnych dysków.
                foreach (DriveInfo drive in drives)
                {
                    TreeViewItem driveNode = CreateDirectoryNode(
                        drive.Name,
                        drive.Name,
                        true);

                    computerNode.Items.Add(driveNode);
                }

                // Dodanie głównego elementu do drzewa.
                ExplorerTree.Items.Add(computerNode);
            }
            catch (UnauthorizedAccessException)
            {
                // Obsługa braku uprawnień.
                MessageBox.Show(
                    "Brak uprawnień do odczytu dysków.",
                    "Brak dostępu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (IOException)
            {
                // Obsługa błędu odczytu dysków.
                MessageBox.Show(
                    "Nie można odczytać dostępnych dysków.",
                    "Błąd odczytu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // Metoda tworząca nagłówek elementu drzewa.
        // Nagłówek składa się z ikony oraz nazwy.
        private StackPanel CreateNodeHeader(
            string name,
            string iconCode,
            Brush iconColor)
        {
            // Utworzenie kontenera poziomego.
            StackPanel panel = new StackPanel();

            panel.Orientation = Orientation.Horizontal;

            // Utworzenie kontrolki wyświetlającej ikonę.
            TextBlock icon = new TextBlock();

            icon.FontFamily = new FontFamily("Segoe MDL2 Assets");
            icon.Text = iconCode;
            icon.FontSize = 16;
            icon.Foreground = iconColor;
            icon.Margin = new Thickness(0, 0, 7, 0);
            icon.VerticalAlignment = VerticalAlignment.Center;

            // Utworzenie kontrolki wyświetlającej nazwę.
            TextBlock text = new TextBlock();

            text.Text = name;
            text.VerticalAlignment = VerticalAlignment.Center;

            // Dodanie ikony i tekstu do kontenera.
            panel.Children.Add(icon);
            panel.Children.Add(text);

            // Zwrócenie gotowego nagłówka.
            return panel;
        }

        // Metoda tworząca element drzewa katalogów.
        private TreeViewItem CreateDirectoryNode(
            string name,
            string path,
            bool isDrive = false)
        {
            // Utworzenie nowego elementu drzewa.
            TreeViewItem node = new TreeViewItem();

            // Sprawdzenie, czy element reprezentuje dysk.
            if (isDrive)
            {
                node.Header = CreateNodeHeader(
                    name,
                    DriveIcon,
                    Brushes.LightGray);
            }
            else
            {
                // Ustawienie ikony zwykłego katalogu.
                node.Header = CreateNodeHeader(
                    name,
                    FolderIcon,
                    Brushes.Gold);
            }

            // Ustawienie tekstu wykorzystywanego
            // podczas wyszukiwania elementu drzewa.
            TextSearch.SetText(node, name);

            // Zapamiętanie pełnej ścieżki katalogu.
            node.Tag = path;

            // Dodanie znacznika umożliwiającego
            // późniejsze rozwinięcie elementu.
            node.Items.Add(loadingMarker);

            // Podłączenie zdarzenia rozwijania katalogu.
            node.Expanded += DirectoryNode_Expanded;

            // Zwrócenie utworzonego elementu drzewa.
            return node;
        }

        // Metoda wywoływana podczas rozwijania katalogu.
        private async void DirectoryNode_Expanded(
            object sender,
            RoutedEventArgs e)
        {
            // Sprawdzenie typu elementu wywołującego zdarzenie.
            if (sender is not TreeViewItem node)
            {
                return;
            }

            // Zapobieganie obsłudze zdarzenia
            // pochodzącego z katalogu podrzędnego.
            if (e.OriginalSource != node)
            {
                return;
            }

            // Oznaczenie zdarzenia jako obsłużonego.
            e.Handled = true;

            // Sprawdzenie, czy zawartość katalogu
            // nie została wcześniej wczytana.
            if (node.Items.Count != 1 ||
                node.Items[0] != loadingMarker)
            {
                return;
            }

            // Pobranie ścieżki katalogu.
            if (node.Tag is not string path)
            {
                return;
            }

            // Usunięcie znacznika ładowania.
            node.Items.Clear();

            // Wyświetlenie informacji o wczytywaniu.
            node.Items.Add("Wczytywanie...");

            try
            {
                // Asynchroniczne pobranie katalogów.
                // Operacja wykonywana poza głównym wątkiem WPF.
                List<DirectoryInfo> directories =
                    await Task.Run(
                        () => fileExplorer.GetDirectories(path));

                // Usunięcie komunikatu o wczytywaniu.
                node.Items.Clear();

                // Dodanie znalezionych katalogów.
                foreach (DirectoryInfo directory in directories)
                {
                    TreeViewItem directoryNode =
                        CreateDirectoryNode(
                            directory.Name,
                            directory.FullName);

                    node.Items.Add(directoryNode);
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Przywrócenie możliwości rozwinięcia katalogu.
                RestoreDirectoryNode(node);

                // Wyświetlenie komunikatu o braku uprawnień.
                MessageBox.Show(
                    "Brak uprawnień do otwarcia katalogu:\n" + path,
                    "Brak dostępu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (IOException)
            {
                // Przywrócenie możliwości rozwinięcia katalogu.
                RestoreDirectoryNode(node);

                // Wyświetlenie komunikatu o błędzie odczytu.
                MessageBox.Show(
                    "Nie można odczytać katalogu:\n" + path,
                    "Błąd odczytu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // Metoda przywracająca katalog do stanu początkowego.
        private void RestoreDirectoryNode(TreeViewItem node)
        {
            // Zwinięcie katalogu.
            node.IsExpanded = false;

            // Usunięcie jego aktualnej zawartości.
            node.Items.Clear();

            // Ponowne dodanie znacznika ładowania.
            node.Items.Add(loadingMarker);
        }

        // Metoda wywoływana po zmianie wybranego katalogu.
        private async void ExplorerTree_SelectedItemChanged(
            object sender,
            RoutedPropertyChangedEventArgs<object> e)
        {
            // Zwiększenie identyfikatora żądania.
            fileLoadRequestId++;

            // Zapamiętanie identyfikatora bieżącej operacji.
            long currentRequestId = fileLoadRequestId;

            // Wyczyszczenie poprzedniej listy plików.
            FilesList.ItemsSource = null;

            // NOWA INSTRUKCJA.
            // Zamknięcie poprzedniego podglądu dokumentu.
            ResetPreview();

            // Sprawdzenie, czy wybrano element drzewa.
            if (e.NewValue is not TreeViewItem selectedNode)
            {
                return;
            }

            // Pobranie ścieżki wybranego katalogu.
            if (selectedNode.Tag is not string path)
            {
                return;
            }

            try
            {
                // Asynchroniczne pobranie plików.
                List<FileInformation> files =
                    await Task.Run(
                        () => fileExplorer.GetFiles(path));

                // Sprawdzenie, czy użytkownik
                // nie wybrał w międzyczasie innego katalogu.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                // Przekazanie listy plików do kontrolki ListView.
                FilesList.ItemsSource = files;
            }
            catch (UnauthorizedAccessException)
            {
                // Pominięcie nieaktualnego żądania.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                // Obsługa braku uprawnień.
                MessageBox.Show(
                    "Brak uprawnień do odczytu plików:\n" + path,
                    "Brak dostępu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            catch (IOException)
            {
                // Pominięcie nieaktualnego żądania.
                if (currentRequestId != fileLoadRequestId)
                {
                    return;
                }

                // Obsługa błędu odczytu.
                MessageBox.Show(
                    "Nie można odczytać plików:\n" + path,
                    "Błąd odczytu",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
        }

        // ====================================================
        // NOWA CZĘŚĆ PROGRAMU - OBSŁUGA PODGLĄDU PLIKÓW
        // ====================================================

        // Metoda wywoływana po zmianie zaznaczenia na liście plików.
        private async void FilesList_SelectionChanged(
            object sender,
            SelectionChangedEventArgs e)
        {
            // Zamknięcie poprzedniego podglądu
            // i anulowanie poprzedniej operacji.
            ResetPreview();

            // Sprawdzenie, czy użytkownik wybrał plik.
            if (FilesList.SelectedItem is not FileInformation file)
            {
                return;
            }

            // Wyświetlenie nazwy wybranego pliku.
            PreviewTitle.Text = file.Name;

            // Pełna ścieżka dostępna po najechaniu na tytuł.
            PreviewTitle.ToolTip = file.FullPath;

            // Utworzenie źródła anulowania nowej operacji.
            CancellationTokenSource request =
                new CancellationTokenSource();

            // Zapamiętanie aktualnego żądania podglądu.
            previewCancellation = request;

            // Referencja do tworzonej przeglądarki.
            IFileViewer? viewer = null;

            try
            {
                // Utworzenie odpowiedniej przeglądarki
                // za pomocą naszej fabryki.
                viewer = fileViewerFactory.CreateViewer(
                    file.FullPath);

                // Sprawdzenie, czy format jest obsługiwany.
                if (viewer == null)
                {
                    ShowPreviewMessage(
                        "Podgląd tego formatu pliku " +
                        "nie jest jeszcze dostępny.");

                    return;
                }

                // Wyświetlenie informacji o wczytywaniu.
                ShowPreviewMessage("Wczytywanie pliku...");

                // POLIMORFIZM.
                // Wywołanie metody odpowiedniej przeglądarki
                // poprzez wspólny interfejs IFileViewer.
                FrameworkElement content =
                    await viewer.OpenFileAsync(
                        file.FullPath,
                        request.Token);

                // Sprawdzenie, czy żądanie jest nadal aktualne.
                // Zapobiega wyświetleniu niewłaściwego dokumentu.
                if (!ReferenceEquals(previewCancellation, request) ||
                    request.IsCancellationRequested)
                {
                    return;
                }

                // Wyświetlenie zawartości pliku
                // w prawym panelu aplikacji.
                PreviewContent.Content = content;

                // Zapamiętanie aktualnie używanej przeglądarki.
                currentViewer = viewer;

                // Przekazanie odpowiedzialności za przeglądarkę
                // do pola currentViewer.
                // Blok finally nie zamknie poprawnego podglądu.
                viewer = null;
            }
            catch (OperationCanceledException)
                when (request.IsCancellationRequested)
            {
                // Anulowanie operacji jest normalnym zachowaniem,
                // gdy użytkownik wybierze inny plik.
                // Nie wyświetlamy komunikatu o błędzie.
            }
            catch (UnauthorizedAccessException)
            {
                // Wyświetlenie błędu tylko wtedy,
                // gdy użytkownik nadal oczekuje na ten plik.
                if (ReferenceEquals(previewCancellation, request))
                {
                    ShowPreviewMessage(
                        "Brak uprawnień do odczytu pliku.");
                }
            }
            catch (IOException exception)
            {
                // Obsługa błędów związanych z odczytem pliku.
                if (ReferenceEquals(previewCancellation, request))
                {
                    ShowPreviewMessage(
                        "Nie można otworzyć pliku.\n\n" +
                        exception.Message);
                }
            }
            catch (Exception exception)
            {
                // Obsługa pozostałych wyjątków,
                // które mogą wystąpić podczas tworzenia podglądu.
                if (ReferenceEquals(previewCancellation, request))
                {
                    ShowPreviewMessage(
                        "Wystąpił błąd podczas otwierania pliku.\n\n" +
                        exception.Message);
                }
            }
            finally
            {
                // Zamknięcie przeglądarki, jeżeli operacja
                // została anulowana lub zakończyła się błędem.
                viewer?.CloseFile();

                // Usunięcie referencji do zakończonego żądania,
                // o ile nie rozpoczęto już kolejnej operacji.
                if (ReferenceEquals(previewCancellation, request))
                {
                    previewCancellation = null;
                }

                // Zwolnienie zasobów mechanizmu anulowania.
                request.Dispose();
            }
        }

        // Metoda zamykająca aktualny podgląd
        // i przywracająca jego domyślną zawartość.
        private void ResetPreview()
        {
            // Pobranie referencji do aktualnej operacji.
            CancellationTokenSource? previousRequest =
                previewCancellation;

            // Oznaczenie poprzedniej operacji jako nieaktualnej.
            previewCancellation = null;

            // Anulowanie poprzedniego wczytywania.
            previousRequest?.Cancel();

            // Przywrócenie domyślnego nagłówka.
            PreviewTitle.Text = "Podgląd pliku";

            // Usunięcie podpowiedzi ze ścieżką pliku.
            PreviewTitle.ToolTip = null;

            // Przywrócenie domyślnej zawartości panelu.
            PreviewContent.Content = defaultPreviewContent;

            // Zamknięcie aktualnej przeglądarki,
            // jeżeli została wcześniej utworzona.
            currentViewer?.CloseFile();

            // Usunięcie referencji do poprzedniej przeglądarki.
            currentViewer = null;
        }

        // Metoda wyświetlająca komunikaty w panelu podglądu.
        private void ShowPreviewMessage(string message)
        {
            // Utworzenie kontrolki tekstowej.
            TextBlock messageText = new TextBlock();

            // Ustawienie treści komunikatu.
            messageText.Text = message;

            // Ustawienie kolorystyki.
            messageText.Foreground = Brushes.White;

            // Ustawienie rozmiaru czcionki.
            messageText.FontSize = 16;

            // Wyśrodkowanie komunikatu.
            messageText.HorizontalAlignment =
                HorizontalAlignment.Center;

            messageText.VerticalAlignment =
                VerticalAlignment.Center;

            // Wyśrodkowanie tekstu wewnątrz kontrolki.
            messageText.TextAlignment = TextAlignment.Center;

            // Automatyczne zawijanie długiego tekstu.
            messageText.TextWrapping = TextWrapping.Wrap;

            // Ustawienie odstępu od krawędzi panelu.
            messageText.Margin = new Thickness(20);

            // Wyświetlenie komunikatu w panelu podglądu.
            PreviewContent.Content = messageText;
        }

        // Metoda wywoływana podczas zamykania głównego okna.
        protected override void OnClosed(EventArgs e)
        {
            // Unieważnienie oczekujących żądań listy plików.
            fileLoadRequestId++;

            // Zamknięcie podglądu i anulowanie operacji.
            ResetPreview();

            // Wywołanie metody klasy bazowej Window.
            base.OnClosed(e);
        }
    }
}