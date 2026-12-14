// Udostępnienie podstawowych klas platformy .NET.
using System;

// Udostępnienie mechanizmów obsługi plików.
using System.IO;

// Udostępnienie podstawowych elementów WPF.
using System.Windows;

// Udostępnienie kontrolek interfejsu graficznego.
using System.Windows.Controls;

// Udostępnienie mechanizmów obsługi kolorów.
using System.Windows.Media;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Udostępnienie podstawowych mechanizmów WebView2.
using Microsoft.Web.WebView2.Core;

// Udostępnienie kontrolki WebView2 dla WPF.
using Microsoft.Web.WebView2.Wpf;

// Przestrzeń nazw przeznaczona dla przeglądarek plików.
namespace PrzegladarkaPlikow.Viewers
{
    // Klasa odpowiedzialna za wyświetlanie dokumentów PDF.
    // Dziedziczy po abstrakcyjnej klasie FileViewer.
    public class PdfViewer : FileViewer
    {
        // Prywatne pole przechowujące aktualną kontrolkę WebView2.
        // Wartość null oznacza brak aktywnej kontrolki.
        private WebView2? webView;

        // Nadpisanie metody abstrakcyjnej z klasy bazowej.
        public override async Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Zamknięcie poprzedniego dokumentu.
            CloseFile();

            // Sprawdzenie anulowania operacji.
            cancellationToken.ThrowIfCancellationRequested();

            // Pobranie pełnej ścieżki dokumentu.
            string fullPath = Path.GetFullPath(filePath);

            // Wstępne sprawdzenie nagłówka pliku PDF.
            // Operacja wykonywana poza głównym wątkiem WPF.
            await Task.Run(
                () => ValidatePdf(fullPath),
                cancellationToken);

            // Ponowne sprawdzenie anulowania.
            cancellationToken.ThrowIfCancellationRequested();

            // Zamiana ścieżki systemowej na adres URI.
            Uri documentUri = new Uri(fullPath);

            // Utworzenie głównego kontenera podglądu.
            Grid container = new Grid();

            container.Background = Brushes.White;

            // Utworzenie kontrolki WebView2.
            WebView2 browser = new WebView2();

            // Zapamiętanie aktywnej kontrolki.
            webView = browser;

            // Zablokowanie przeciągania zewnętrznych plików
            // bezpośrednio do kontrolki przeglądarki.
            browser.AllowExternalDrop = false;

            // Dodanie kontrolki do kontenera.
            container.Children.Add(browser);

            // Inicjalizacja WebView2 dopiero po umieszczeniu
            // kontrolki w głównym oknie aplikacji.
            browser.Loaded += async (sender, e) =>
            {
                // Sprawdzenie, czy dokument jest nadal aktualny.
                if (!ReferenceEquals(webView, browser))
                {
                    return;
                }

                try
                {
                    // Ustalenie folderu danych WebView2.
                    // Dane zapisywane są w profilu użytkownika,
                    // a nie w folderze przeglądanego dokumentu.
                    string userDataFolder = Path.Combine(
                        Environment.GetFolderPath(
                            Environment.SpecialFolder.LocalApplicationData),
                        "PrzegladarkaPlikow",
                        "WebView2");

                    // Utworzenie środowiska WebView2.
                    CoreWebView2Environment environment =
                        await CoreWebView2Environment.CreateAsync(
                            userDataFolder: userDataFolder);

                    // Sprawdzenie aktualności podglądu.
                    if (!ReferenceEquals(webView, browser))
                    {
                        return;
                    }

                    // Asynchroniczna inicjalizacja silnika.
                    await browser.EnsureCoreWebView2Async(
                        environment);

                    // Ponowne sprawdzenie aktualności dokumentu.
                    if (!ReferenceEquals(webView, browser))
                    {
                        return;
                    }

                    // Pobranie głównego obiektu silnika WebView2.
                    CoreWebView2 core = browser.CoreWebView2;

                    // Skonfigurowanie ustawień bezpieczeństwa.
                    ConfigureSecurity(
                        core,
                        environment,
                        documentUri);

                    // Obsługa błędów podczas nawigacji.
                    core.NavigationCompleted += (s, args) =>
                    {
                        // Pominięcie nieaktualnych dokumentów.
                        if (!ReferenceEquals(webView, browser))
                        {
                            return;
                        }

                        // Anulowanie nawigacji nie jest błędem.
                        if (!args.IsSuccess &&
                            args.WebErrorStatus !=
                            CoreWebView2WebErrorStatus.OperationCanceled)
                        {
                            ShowError(
                                container,
                                browser,
                                "Nie można wyświetlić dokumentu PDF.\n\n" +
                                args.WebErrorStatus);
                        }
                    };

                    // Otwarcie wybranego dokumentu PDF.
                    core.Navigate(documentUri.AbsoluteUri);
                }
                catch (Exception exception)
                {
                    // Wyświetlenie błędu tylko wtedy,
                    // gdy dokument jest nadal aktualny.
                    if (ReferenceEquals(webView, browser))
                    {
                        ShowError(
                            container,
                            browser,
                            "Nie można uruchomić podglądu PDF.\n\n" +
                            exception.Message);
                    }
                }
            };

            // Zapamiętanie ścieżki otwartego dokumentu.
            // Właściwość pochodzi z klasy bazowej FileViewer.
            CurrentFilePath = fullPath;

            // Zwrócenie gotowego kontenera podglądu.
            // Inicjalizacja silnika nastąpi po zdarzeniu Loaded.
            return container;
        }

        // ====================================================
        // WSTĘPNA WERYFIKACJA PLIKU PDF
        // ====================================================

        // Metoda sprawdzająca podstawową sygnaturę pliku.
        private void ValidatePdf(string filePath)
        {
            // Otwarcie dokumentu wyłącznie do odczytu.
            using FileStream stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            // Prawidłowy nagłówek PDF zaczyna się od %PDF-.
            byte[] expectedHeader =
            {
                37, 80, 68, 70, 45
            };

            // Sprawdzenie kolejnych bajtów nagłówka.
            foreach (byte expectedByte in expectedHeader)
            {
                if (stream.ReadByte() != expectedByte)
                {
                    throw new IOException(
                        "Plik nie posiada prawidłowego nagłówka PDF.");
                }
            }
        }

        // ====================================================
        // KONFIGURACJA BEZPIECZEŃSTWA WEBVIEW2
        // ====================================================

        // Prywatna metoda konfigurująca ustawienia przeglądarki.
        private void ConfigureSecurity(
            CoreWebView2 core,
            CoreWebView2Environment environment,
            Uri documentUri)
        {
            // Pobranie ustawień silnika.
            CoreWebView2Settings settings = core.Settings;

            // Wyłączenie narzędzi deweloperskich.
            settings.AreDevToolsEnabled = false;

            // Wyłączenie domyślnego menu kontekstowego.
            settings.AreDefaultContextMenusEnabled = false;

            // Wyłączenie skryptów wykonywanych przez
            // zwykłą zawartość internetową.
            settings.IsScriptEnabled = false;

            // Wyłączenie komunikacji stron z aplikacją.
            settings.IsWebMessageEnabled = false;

            // Zablokowanie dostępu do obiektów aplikacji.
            settings.AreHostObjectsAllowed = false;

            // Wyłączenie automatycznego uzupełniania formularzy.
            settings.IsGeneralAutofillEnabled = false;

            // Wyłączenie zapamiętywania haseł.
            settings.IsPasswordAutosaveEnabled = false;

            // Ukrycie przycisków zapisywania dokumentów PDF.
            // Operator | pozwala połączyć kilka wartości enum.
            settings.HiddenPdfToolbarItems =
                CoreWebView2PdfToolbarItems.Save |
                CoreWebView2PdfToolbarItems.SaveAs;

            // Blokowanie nawigacji do innych dokumentów
            // i zewnętrznych stron internetowych.
            core.NavigationStarting += (sender, e) =>
            {
                // Sprawdzenie, czy adres jest prawidłowy.
                if (!Uri.TryCreate(
                    e.Uri,
                    UriKind.Absolute,
                    out Uri? requestedUri))
                {
                    e.Cancel = true;
                    return;
                }

                // Zezwolenie wyłącznie na aktualny dokument.
                // Pomijamy fragment URI, ponieważ może on
                // określać numer strony dokumentu PDF.
                bool allowed =
                    requestedUri.IsFile &&
                    string.Equals(
                        requestedUri.LocalPath,
                        documentUri.LocalPath,
                        StringComparison.OrdinalIgnoreCase);

                // Anulowanie niedozwolonej nawigacji.
                e.Cancel = !allowed;
            };

            // Blokowanie zewnętrznej nawigacji w ramkach.
            core.FrameNavigationStarting += (sender, e) =>
            {
                if (!Uri.TryCreate(
                    e.Uri,
                    UriKind.Absolute,
                    out Uri? requestedUri))
                {
                    e.Cancel = true;
                    return;
                }

                // Zezwolenie na wewnętrzne mechanizmy
                // przeglądarki oraz aktualny dokument.
                bool allowed =
                    e.Uri == "about:blank" ||
                    requestedUri.Scheme == "chrome-extension" ||
                    (requestedUri.IsFile &&
                     string.Equals(
                         requestedUri.LocalPath,
                         documentUri.LocalPath,
                         StringComparison.OrdinalIgnoreCase));

                e.Cancel = !allowed;
            };

            // Blokowanie otwierania nowych okien.
            core.NewWindowRequested += (sender, e) =>
            {
                e.Handled = true;
            };

            // Blokowanie uruchamiania zewnętrznych aplikacji
            // poprzez specjalne adresy URI.
            core.LaunchingExternalUriScheme += (sender, e) =>
            {
                e.Cancel = true;
            };

            // Blokowanie pobierania plików.
            core.DownloadStarting += (sender, e) =>
            {
                e.Cancel = true;
                e.Handled = true;
            };

            // Blokowanie okna zapisywania plików.
            core.SaveAsUIShowing += (sender, e) =>
            {
                e.Cancel = true;
            };

            // Odrzucanie żądań dostępu do dodatkowych
            // uprawnień, np. kamery lub mikrofonu.
            core.PermissionRequested += (sender, e) =>
            {
                e.State =
                    CoreWebView2PermissionState.Deny;
            };

            // Dodanie filtrów żądań internetowych HTTP.
            core.AddWebResourceRequestedFilter(
                "http://*",
                CoreWebView2WebResourceContext.All,
                CoreWebView2WebResourceRequestSourceKinds.All);

            // Dodanie filtrów żądań internetowych HTTPS.
            core.AddWebResourceRequestedFilter(
                "https://*",
                CoreWebView2WebResourceContext.All,
                CoreWebView2WebResourceRequestSourceKinds.All);

            // Blokowanie przechwyconych żądań internetowych.
            core.WebResourceRequested += (sender, e) =>
            {
                // Zwrócenie odpowiedzi HTTP 403 - brak dostępu.
                e.Response =
                    environment.CreateWebResourceResponse(
                        null,
                        403,
                        "Forbidden",
                        "");
            };
        }

        // ====================================================
        // OBSŁUGA BŁĘDÓW
        // ====================================================

        // Metoda wyświetlająca komunikat w panelu podglądu.
        private void ShowError(
            Grid container,
            WebView2 browser,
            string message)
        {
            // Ukrycie kontrolki przeglądarki.
            browser.Visibility = Visibility.Collapsed;

            // Utworzenie kontrolki tekstowej.
            TextBlock errorText = new TextBlock();

            // Ustawienie treści komunikatu.
            errorText.Text = message;

            // Ustawienie wyglądu komunikatu.
            errorText.Foreground = Brushes.DarkRed;
            errorText.FontSize = 16;
            errorText.Margin = new Thickness(20);

            // Automatyczne zawijanie tekstu.
            errorText.TextWrapping = TextWrapping.Wrap;

            // Wyśrodkowanie komunikatu.
            errorText.TextAlignment = TextAlignment.Center;

            errorText.HorizontalAlignment =
                HorizontalAlignment.Center;

            errorText.VerticalAlignment =
                VerticalAlignment.Center;

            // Dodanie komunikatu do panelu.
            container.Children.Add(errorText);
        }

        // ====================================================
        // ZAMYKANIE DOKUMENTU
        // ====================================================

        // Nadpisanie metody wirtualnej klasy bazowej.
        public override void CloseFile()
        {
            // Pobranie aktualnej kontrolki.
            WebView2? previousBrowser = webView;

            // Usunięcie referencji do aktywnej kontrolki.
            webView = null;

            // Zwolnienie zasobów silnika WebView2.
            previousBrowser?.Dispose();

            // Wywołanie metody klasy bazowej.
            // Usuwa informację o ścieżce dokumentu.
            base.CloseFile();
        }
    }
}