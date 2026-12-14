using System;
using System.IO;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace PrzegladarkaPlikow.Services
{
    // Klasa odpowiada za konwersję dokumentów Office
    // do formatu PDF za pomocą LibreOffice.
    public class OfficeConverter
    {
        // Domyślna lokalizacja LibreOffice w systemie Windows.
        private readonly string libreOfficePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "LibreOffice",
            "program",
            "soffice.com");

        // Maksymalny rozmiar dokumentu: 50 MiB.
        private const long MaxFileSize = 50L * 1024 * 1024;

        // Maksymalny czas pracy procesu konwersji w sekundach.
        private const int ConversionTimeoutSeconds = 60;

        // Sprawdza, czy LibreOffice jest dostępny.
        public bool IsAvailable()
        {
            return File.Exists(libreOfficePath);
        }

        // Asynchronicznie konwertuje dokument Office do PDF.
        public async Task<ConvertedDocument> ConvertToPdfAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Sprawdzenie, czy operacja nie została anulowana.
            cancellationToken.ThrowIfCancellationRequested();

            // Sprawdzenie dostępności LibreOffice.
            if (!IsAvailable())
            {
                throw new InvalidOperationException(
                    "Nie znaleziono zainstalowanego LibreOffice.");
            }

            // Pobranie pełnej ścieżki dokumentu.
            string fullPath = Path.GetFullPath(filePath);

            // Pobranie rozszerzenia dokumentu.
            string extension = Path.GetExtension(fullPath)
                .ToLowerInvariant();

            // Wybór odpowiedniego filtra eksportu PDF
            // w zależności od rodzaju dokumentu.
            string pdfFilter = GetPdfFilter(extension);

            // Utworzenie unikalnego folderu tymczasowego.
            string temporaryDirectory = Directory
                .CreateTempSubdirectory("PrzegladarkaPlikow-")
                .FullName;

            try
            {
                // Ścieżka roboczej kopii dokumentu.
                string inputPath = Path.Combine(
                    temporaryDirectory,
                    "document" + extension);

                // Ścieżka wynikowego dokumentu PDF.
                string pdfPath = Path.Combine(
                    temporaryDirectory,
                    "document.pdf");

                // Oryginał otwieramy wyłącznie do odczytu.
                // LibreOffice otrzyma tylko jego kopię.
                await using (FileStream source = new FileStream(
                    fullPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    useAsync: true))
                {
                    // Sprawdzenie rozmiaru dokumentu.
                    if (source.Length == 0)
                    {
                        throw new IOException(
                            "Dokument jest pusty.");
                    }

                    if (source.Length > MaxFileSize)
                    {
                        throw new IOException(
                            "Dokument przekracza limit 50 MiB.");
                    }

                    // Tworzenie kopii roboczej dokumentu.
                    await using FileStream destination =
                        new FileStream(
                            inputPath,
                            FileMode.CreateNew,
                            FileAccess.Write,
                            FileShare.None,
                            81920,
                            useAsync: true);

                    // Asynchroniczne kopiowanie zawartości.
                    await source.CopyToAsync(
                        destination,
                        cancellationToken);
                }

                // Utworzenie niezależnego profilu LibreOffice.
                string profileDirectory = Path.Combine(
                    temporaryDirectory,
                    "profile");

                await CreateProfileAsync(
                    profileDirectory,
                    cancellationToken);

                // LibreOffice wymaga ścieżki profilu w formacie URI.
                string profileUri = new Uri(
                    profileDirectory + Path.DirectorySeparatorChar)
                    .AbsoluteUri;

                // Konfiguracja uruchamianego procesu.
                ProcessStartInfo startInfo = new ProcessStartInfo
                {
                    FileName = libreOfficePath,

                    // Uruchomienie bez pośrednictwa powłoki Windows.
                    UseShellExecute = false,

                    // Nie pokazujemy okna wiersza poleceń.
                    CreateNoWindow = true,

                    WorkingDirectory = temporaryDirectory
                };

                // Każdy argument dodajemy osobno.
                // Dzięki temu poprawnie obsługujemy spacje w ścieżkach.
                startInfo.ArgumentList.Add(
                    "-env:UserInstallation=" + profileUri);

                startInfo.ArgumentList.Add("--headless");
                startInfo.ArgumentList.Add("--norestore");
                startInfo.ArgumentList.Add("--convert-to");

                // Zastosowanie filtra odpowiedniego
                // dla dokumentu Word lub Excel.
                startInfo.ArgumentList.Add(pdfFilter);

                startInfo.ArgumentList.Add("--outdir");
                startInfo.ArgumentList.Add(temporaryDirectory);
                startInfo.ArgumentList.Add(inputPath);

                cancellationToken.ThrowIfCancellationRequested();

                // Utworzenie obiektu reprezentującego proces.
                using Process process = new Process();

                process.StartInfo = startInfo;

                // Uruchomienie LibreOffice.
                if (!process.Start())
                {
                    throw new IOException(
                        "Nie udało się uruchomić LibreOffice.");
                }

                // Utworzenie limitu czasu konwersji.
                using CancellationTokenSource timeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(
                            ConversionTimeoutSeconds));

                // Połączenie anulowania przez użytkownika
                // z automatycznym limitem czasu.
                using CancellationTokenSource linkedCancellation =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        cancellationToken,
                        timeout.Token);

                try
                {
                    // Oczekiwanie bez blokowania interfejsu aplikacji.
                    await process.WaitForExitAsync(
                        linkedCancellation.Token);
                }
                catch (OperationCanceledException)
                {
                    // Próba zatrzymania procesu i jego procesów potomnych.
                    await StopProcessAsync(process);

                    // Anulowanie przez użytkownika ma pierwszeństwo.
                    cancellationToken.ThrowIfCancellationRequested();

                    throw new TimeoutException(
                        "Przekroczono czas konwersji dokumentu.");
                }

                cancellationToken.ThrowIfCancellationRequested();

                // Sprawdzenie kodu zakończenia procesu.
                if (process.ExitCode != 0)
                {
                    throw new IOException(
                        "Błąd konwersji LibreOffice. Kod: "
                        + process.ExitCode);
                }

                // Sam kod zakończenia nie wystarcza.
                // Sprawdzamy również, czy faktycznie powstał PDF.
                if (!File.Exists(pdfPath) ||
                    new FileInfo(pdfPath).Length == 0)
                {
                    throw new IOException(
                        "LibreOffice nie utworzył dokumentu PDF.");
                }

                // Przekazujemy wynik wraz z mechanizmem
                // późniejszego usuwania plików tymczasowych.
                return new ConvertedDocument(
                    pdfPath,
                    temporaryDirectory);
            }
            catch
            {
                // W przypadku błędu próbujemy posprzątać
                // wszystkie pliki utworzone podczas konwersji.
                DeleteTemporaryDirectory(temporaryDirectory);

                // Przekazujemy oryginalny wyjątek wyżej.
                throw;
            }
        }

        // Zwraca filtr eksportu PDF odpowiedni
        // dla rozszerzenia dokumentu.
        private static string GetPdfFilter(string extension)
        {
            return extension switch
            {
                // Dokumenty Microsoft Word.
                ".doc" or
                ".docx" => "pdf:writer_pdf_Export",

                // Arkusze Microsoft Excel.
                // XLSM może zawierać makra, dlatego podczas
                // konwersji używamy osobnego profilu
                // z konfiguracją blokującą ich wykonywanie.
                ".xls" or
                ".xlsx" or
                ".xlsm" => "pdf:calc_pdf_Export",

                // Pozostałe formaty nie są jeszcze
                // obsługiwane przez mechanizm konwersji.
                _ => throw new NotSupportedException(
                    "Nieobsługiwany format dokumentu.")
            };
        }

        // Tworzy osobny profil z ustawieniami bezpieczeństwa.
        private static async Task CreateProfileAsync(
            string profileDirectory,
            CancellationToken cancellationToken)
        {
            string userDirectory = Path.Combine(
                profileDirectory,
                "user");

            Directory.CreateDirectory(userDirectory);

            string configurationPath = Path.Combine(
                userDirectory,
                "registrymodifications.xcu");

            // Konfiguracja XML:
            // - wyłączenie wykonywania makr,
            // - najwyższy poziom bezpieczeństwa makr,
            // - wyłączenie aktualizacji odnośników w Writerze,
            // - wyłączenie aktualizacji odnośników w Calc.
            string configuration = """
                <?xml version="1.0" encoding="UTF-8"?>
                <oor:items xmlns:oor="http://openoffice.org/2001/registry">
                    <item oor:path="/org.openoffice.Office.Common/Security/Scripting">
                        <prop oor:name="DisableMacrosExecution" oor:op="fuse">
                            <value>true</value>
                        </prop>
                        <prop oor:name="MacroSecurityLevel" oor:op="fuse">
                            <value>3</value>
                        </prop>
                    </item>
                    <item oor:path="/org.openoffice.Office.Writer/Content/Update">
                        <prop oor:name="Link" oor:op="fuse">
                            <value>0</value>
                        </prop>
                    </item>
                    <item oor:path="/org.openoffice.Office.Calc/Content/Update">
                        <prop oor:name="Link" oor:op="fuse">
                            <value>1</value>
                        </prop>
                    </item>
                </oor:items>
                """;

            await File.WriteAllTextAsync(
                configurationPath,
                configuration,
                cancellationToken);
        }

        // Próbuje zatrzymać proces podczas anulowania konwersji.
        private static async Task StopProcessAsync(Process process)
        {
            try
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);

                    await process.WaitForExitAsync()
                        .WaitAsync(TimeSpan.FromSeconds(5));
                }
            }
            catch (Exception exception)
            {
                // Nie ukrywamy pierwotnego błędu konwersji.
                Debug.WriteLine(
                    "Błąd zatrzymywania LibreOffice: "
                    + exception.Message);
            }
        }

        // Usuwa folder tymczasowy należący do konwersji.
        private static void DeleteTemporaryDirectory(
            string directoryPath)
        {
            try
            {
                if (Directory.Exists(directoryPath))
                {
                    Directory.Delete(
                        directoryPath,
                        recursive: true);
                }
            }
            catch (IOException exception)
            {
                Debug.WriteLine(exception.Message);
            }
            catch (UnauthorizedAccessException exception)
            {
                Debug.WriteLine(exception.Message);
            }
        }

        // Klasa reprezentująca wynik konwersji.
        // Implementuje IDisposable, aby umożliwić
        // uporządkowane zwalnianie zasobów.
        public sealed class ConvertedDocument : IDisposable
        {
            private string? temporaryDirectory;

            // Publiczna właściwość dostępna tylko do odczytu.
            public string PdfPath { get; }

            internal ConvertedDocument(
                string pdfPath,
                string temporaryDirectory)
            {
                PdfPath = pdfPath;

                this.temporaryDirectory = temporaryDirectory;
            }

            // Usuwa pliki tymczasowe po zakończeniu podglądu.
            public void Dispose()
            {
                // Zapobiega wielokrotnemu usuwaniu tego samego folderu.
                string? directory = Interlocked.Exchange(
                    ref temporaryDirectory,
                    null);

                if (directory != null)
                {
                    DeleteTemporaryDirectory(directory);
                }
            }
        }
    }
}