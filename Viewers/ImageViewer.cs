// Udostępnienie podstawowych klas platformy .NET.
using System;

// Udostępnienie podstawowych elementów WPF.
using System.Windows;

// Udostępnienie kontrolek interfejsu graficznego.
using System.Windows.Controls;

// Udostępnienie obsługi klawiatury i myszy.
using System.Windows.Input;

// Udostępnienie mechanizmów obsługi plików.
using System.IO;

// Udostępnienie mechanizmów obsługi grafiki i kolorów.
using System.Windows.Media;

// Udostępnienie mechanizmów odczytywania obrazów.
using System.Windows.Media.Imaging;

// Udostępnienie mechanizmu anulowania operacji.
using System.Threading;

// Udostępnienie mechanizmów pracy asynchronicznej.
using System.Threading.Tasks;

// Przestrzeń nazw przeznaczona dla przeglądarek plików.
namespace PrzegladarkaPlikow.Viewers
{
    // Klasa odpowiedzialna za wyświetlanie plików graficznych.
    // Dziedziczy po abstrakcyjnej klasie FileViewer.
    public class ImageViewer : FileViewer
    {
        // Maksymalny rozmiar pliku graficznego - 50 MiB.
        private const long MaxFileSize = 50L * 1024 * 1024;

        // Maksymalna liczba pikseli - 24 miliony.
        private const long MaxPixelCount = 24000000;

        // Minimalne powiększenie względem dopasowania.
        private const double MinZoom = 0.25;

        // Maksymalne powiększenie względem dopasowania.
        private const double MaxZoom = 8.0;

        // Współczynnik pojedynczego powiększenia.
        private const double ZoomStep = 1.2;

        // Nadpisanie metody abstrakcyjnej z klasy bazowej.
        public override async Task<FrameworkElement> OpenFileAsync(
            string filePath,
            CancellationToken cancellationToken = default)
        {
            // Zamknięcie poprzedniego pliku.
            CloseFile();

            // Sprawdzenie anulowania operacji.
            cancellationToken.ThrowIfCancellationRequested();

            // Odczyt i dekodowanie obrazu poza głównym
            // wątkiem interfejsu graficznego.
            BitmapSource bitmap = await Task.Run(
                () => LoadImage(filePath, cancellationToken),
                cancellationToken);

            // Ponowne sprawdzenie anulowania.
            cancellationToken.ThrowIfCancellationRequested();

            // Utworzenie kompletnego panelu podglądu obrazu.
            FrameworkElement preview = CreateImagePreview(bitmap);

            // Zapamiętanie ścieżki otwartego pliku.
            // Właściwość pochodzi z klasy bazowej FileViewer.
            CurrentFilePath = filePath;

            // Zwrócenie gotowego panelu podglądu.
            return preview;
        }

        // ====================================================
        // TWORZENIE PANELU PODGLĄDU OBRAZU
        // ====================================================

        // Prywatna metoda odpowiedzialna za utworzenie
        // obrazu, paska narzędzi oraz obsługi myszy.
        private FrameworkElement CreateImagePreview(
            BitmapSource bitmap)
        {
            // Aktualne powiększenie względem dopasowania.
            // Wartość 1.0 oznacza 100% dopasowanego widoku.
            double zoom = 1.0;

            // Aktualna skala wyświetlania obrazu.
            double currentScale = 1.0;

            // Aktualny kąt obrotu obrazu.
            int rotationAngle = 0;

            // Informacja, czy użytkownik przesuwa obraz.
            bool isDragging = false;

            // Początkowa pozycja kursora podczas przesuwania.
            Point dragStart = new Point();

            // Początkowe przesunięcie poziome i pionowe.
            double dragStartHorizontal = 0;
            double dragStartVertical = 0;

            // Utworzenie głównego kontenera panelu.
            Grid root = new Grid();

            root.Background = new SolidColorBrush(
                Color.FromRgb(25, 35, 51));

            // Pierwszy wiersz - pasek narzędzi.
            root.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = GridLength.Auto
                });

            // Drugi wiersz - obszar wyświetlania obrazu.
            root.RowDefinitions.Add(
                new RowDefinition
                {
                    Height = new GridLength(
                        1, GridUnitType.Star)
                });

            // Utworzenie paska narzędzi.
            StackPanel toolbar = new StackPanel();

            toolbar.Background = new SolidColorBrush(
                Color.FromRgb(38, 52, 73));

            // Kontener układający przyciski.
            // Przy małej szerokości przyciski przejdą
            // automatycznie do następnego wiersza.
            WrapPanel buttons = new WrapPanel();

            buttons.Margin = new Thickness(5);

            // Kontrolka informująca o powiększeniu.
            TextBlock zoomText = new TextBlock();

            zoomText.Text = "100%";
            zoomText.Foreground = Brushes.White;
            zoomText.FontSize = 14;
            zoomText.MinWidth = 65;
            zoomText.TextAlignment = TextAlignment.Center;
            zoomText.VerticalAlignment = VerticalAlignment.Center;

            // Podpowiedź informująca o znaczeniu procentów.
            zoomText.ToolTip =
                "Powiększenie względem dopasowanego widoku";

            // Informacja o rozdzielczości obrazu.
            TextBlock imageInfo = new TextBlock();

            imageInfo.Text =
                $"{bitmap.PixelWidth} × {bitmap.PixelHeight} px" +
                " | Ctrl + rolka: zoom" +
                " | Przeciągnij: przesuń";

            imageInfo.Foreground = Brushes.LightGray;
            imageInfo.FontSize = 12;
            imageInfo.TextWrapping = TextWrapping.Wrap;
            imageInfo.Margin = new Thickness(10, 0, 10, 8);

            // Dodanie kontenera przycisków i informacji.
            toolbar.Children.Add(buttons);
            toolbar.Children.Add(imageInfo);

            // Umieszczenie paska narzędzi w pierwszym wierszu.
            Grid.SetRow(toolbar, 0);
            root.Children.Add(toolbar);

            // =================================================
            // OBSZAR WYŚWIETLANIA I PRZEWIJANIA OBRAZU
            // =================================================

            // ScrollViewer umożliwia przewijanie obrazu
            // większego od dostępnego obszaru.
            ScrollViewer scrollViewer = new ScrollViewer();

            // Stała widoczność pasków przewijania zapewnia
            // stabilny rozmiar obszaru dopasowania.
            scrollViewer.HorizontalScrollBarVisibility =
                ScrollBarVisibility.Visible;

            scrollViewer.VerticalScrollBarVisibility =
                ScrollBarVisibility.Visible;

            // Przewijanie według jednostek graficznych WPF.
            scrollViewer.CanContentScroll = false;

            // Wyłączenie domyślnego przesuwania dotykowego.
            // Przesuwanie myszą realizujemy samodzielnie.
            scrollViewer.PanningMode = PanningMode.None;

            // Utworzenie obszaru przechowującego obraz.
            Canvas canvas = new Canvas();

            canvas.Background = new SolidColorBrush(
                Color.FromRgb(25, 35, 51));

            // Początkowe wymiary obszaru.
            canvas.Width = 1;
            canvas.Height = 1;

            // Ustawienie kursora w kształcie rączki.
            canvas.Cursor = Cursors.Hand;

            // Ukrycie elementów wychodzących poza obszar.
            canvas.ClipToBounds = true;

            // Utworzenie kontrolki wyświetlającej obraz.
            Image image = new Image();

            // Przekazanie odczytanej bitmapy.
            image.Source = bitmap;

            // Wymiary kontrolki obliczamy samodzielnie,
            // dlatego zachowujemy proporcje w obliczeniach.
            image.Stretch = Stretch.Fill;

            // Obsługa zdarzeń myszy należy do Canvas.
            image.IsHitTestVisible = false;

            // Ustawienie środka obrotu obrazu.
            image.RenderTransformOrigin = new Point(0.5, 0.5);

            // Utworzenie transformacji odpowiedzialnej za obrót.
            RotateTransform rotation = new RotateTransform();

            image.RenderTransform = rotation;

            // Ustawienie wysokiej jakości skalowania.
            RenderOptions.SetBitmapScalingMode(
                image,
                BitmapScalingMode.HighQuality);

            // Dodanie obrazu do obszaru Canvas.
            canvas.Children.Add(image);

            // Umieszczenie obszaru w kontrolce przewijania.
            scrollViewer.Content = canvas;

            // Umieszczenie podglądu w drugim wierszu.
            Grid.SetRow(scrollViewer, 1);
            root.Children.Add(scrollViewer);

            // =================================================
            // OBLICZANIE ROZMIARU I POŁOŻENIA OBRAZU
            // =================================================

            // Lokalna metoda aktualizująca wymiary obrazu.
            void UpdateImageLayout()
            {
                // Pobranie dostępnej szerokości i wysokości.
                double viewportWidth = scrollViewer.ViewportWidth;
                double viewportHeight = scrollViewer.ViewportHeight;

                // Sprawdzenie, czy panel jest już wyświetlany.
                if (viewportWidth <= 0 ||
                    viewportHeight <= 0 ||
                    double.IsInfinity(viewportWidth) ||
                    double.IsInfinity(viewportHeight))
                {
                    return;
                }

                // Sprawdzenie, czy obrót zamienia
                // szerokość obrazu z jego wysokością.
                bool swapDimensions =
                    rotationAngle == 90 ||
                    rotationAngle == 270;

                // Wymiary obrazu po uwzględnieniu obrotu.
                double rotatedWidth = swapDimensions
                    ? bitmap.PixelHeight
                    : bitmap.PixelWidth;

                double rotatedHeight = swapDimensions
                    ? bitmap.PixelWidth
                    : bitmap.PixelHeight;

                // Pozostawienie niewielkiego marginesu.
                double availableWidth =
                    Math.Max(1, viewportWidth - 16);

                double availableHeight =
                    Math.Max(1, viewportHeight - 16);

                // Obliczenie skali dopasowania obrazu.
                double fitScale = Math.Min(
                    availableWidth / rotatedWidth,
                    availableHeight / rotatedHeight);

                // Uwzględnienie aktualnego powiększenia.
                currentScale = fitScale * zoom;

                // Ustawienie wymiarów obrazu.
                image.Width =
                    bitmap.PixelWidth * currentScale;

                image.Height =
                    bitmap.PixelHeight * currentScale;

                // Obliczenie wymiarów po obrocie i skalowaniu.
                double displayWidth =
                    rotatedWidth * currentScale;

                double displayHeight =
                    rotatedHeight * currentScale;

                // Obszar Canvas musi pomieścić cały obraz.
                // Jeżeli obraz jest mniejszy od panelu,
                // Canvas pozostaje wielkości panelu.
                canvas.Width = Math.Max(
                    viewportWidth,
                    displayWidth + 16);

                canvas.Height = Math.Max(
                    viewportHeight,
                    displayHeight + 16);

                // Wyśrodkowanie obrazu w obszarze Canvas.
                Canvas.SetLeft(
                    image,
                    (canvas.Width - image.Width) / 2);

                Canvas.SetTop(
                    image,
                    (canvas.Height - image.Height) / 2);

                // Zastosowanie aktualnego kąta obrotu.
                rotation.Angle = rotationAngle;

                // Aktualizacja informacji o powiększeniu.
                zoomText.Text = $"{zoom * 100:0}%";
            }

            // =================================================
            // POWIĘKSZANIE W KIERUNKU KURSORA
            // =================================================

            // Lokalna metoda zmieniająca powiększenie.
            // Parametr anchor określa punkt odniesienia zoomu.
            void ChangeZoom(double factor, Point anchor)
            {
                // Zapamiętanie poprzedniej skali.
                double oldScale = currentScale;

                // Zapamiętanie środka obszaru obrazu.
                double oldCenterX = canvas.Width / 2;
                double oldCenterY = canvas.Height / 2;

                // Pozycja punktu odniesienia
                // względem widocznego obszaru.
                double viewportX =
                    anchor.X - scrollViewer.HorizontalOffset;

                double viewportY =
                    anchor.Y - scrollViewer.VerticalOffset;

                // Zmiana powiększenia z zachowaniem ograniczeń.
                zoom = Math.Clamp(
                    zoom * factor,
                    MinZoom,
                    MaxZoom);

                // Przeliczenie wymiarów obrazu.
                UpdateImageLayout();

                // Obliczenie stosunku nowej skali do poprzedniej.
                double scaleRatio = currentScale / oldScale;

                // Obliczenie nowego położenia punktu,
                // który wcześniej znajdował się pod kursorem.
                double newAnchorX =
                    canvas.Width / 2 +
                    (anchor.X - oldCenterX) * scaleRatio;

                double newAnchorY =
                    canvas.Height / 2 +
                    (anchor.Y - oldCenterY) * scaleRatio;

                // Aktualizacja układu kontrolek.
                scrollViewer.UpdateLayout();

                // Przesunięcie widoku w taki sposób,
                // aby zachować punkt odniesienia pod kursorem.
                scrollViewer.ScrollToHorizontalOffset(
                    newAnchorX - viewportX);

                scrollViewer.ScrollToVerticalOffset(
                    newAnchorY - viewportY);
            }

            // Metoda pobierająca środek widocznego obszaru.
            Point GetViewportCenter()
            {
                return new Point(
                    scrollViewer.HorizontalOffset +
                    scrollViewer.ViewportWidth / 2,

                    scrollViewer.VerticalOffset +
                    scrollViewer.ViewportHeight / 2);
            }

            // Metoda ustawiająca widok na środku obrazu.
            void CenterImage()
            {
                scrollViewer.UpdateLayout();

                scrollViewer.ScrollToHorizontalOffset(
                    (canvas.Width -
                    scrollViewer.ViewportWidth) / 2);

                scrollViewer.ScrollToVerticalOffset(
                    (canvas.Height -
                    scrollViewer.ViewportHeight) / 2);
            }

            // =================================================
            // OBSŁUGA CTRL + ROLKA MYSZY
            // =================================================

            canvas.PreviewMouseWheel += (sender, e) =>
            {
                // Sprawdzenie, czy użytkownik trzyma CTRL.
                if ((Keyboard.Modifiers &
                    ModifierKeys.Control) != 0)
                {
                    // Pobranie aktualnej pozycji kursora.
                    Point mousePosition = e.GetPosition(canvas);

                    // Obliczenie powiększenia na podstawie
                    // kierunku i wartości obrotu rolki.
                    double factor = Math.Pow(
                        ZoomStep,
                        e.Delta / 120.0);

                    // Powiększenie lub pomniejszenie obrazu.
                    ChangeZoom(factor, mousePosition);

                    // Zablokowanie zwykłego przewijania
                    // podczas używania CTRL + rolka.
                    e.Handled = true;
                }
            };

            // =================================================
            // OBSŁUGA RĄCZKI I PRZESUWANIA OBRAZU
            // =================================================

            // Rozpoczęcie przeciągania obrazu.
            canvas.MouseLeftButtonDown += (sender, e) =>
            {
                // Przechwycenie myszy przez obszar Canvas.
                // Pozwala śledzić ruch również wtedy,
                // gdy kursor wyjdzie poza obszar obrazu.
                if (!canvas.CaptureMouse())
                {
                    return;
                }

                // Włączenie trybu przesuwania.
                isDragging = true;

                // Zapamiętanie pozycji początkowej.
                dragStart = e.GetPosition(scrollViewer);

                // Zapamiętanie początkowego przesunięcia.
                dragStartHorizontal =
                    scrollViewer.HorizontalOffset;

                dragStartVertical =
                    scrollViewer.VerticalOffset;

                // Zmiana kursora podczas przeciągania.
                canvas.Cursor = Cursors.SizeAll;

                // Oznaczenie zdarzenia jako obsłużonego.
                e.Handled = true;
            };

            // Metoda kończąca przeciąganie obrazu.
            void StopDragging()
            {
                // Wyłączenie trybu przeciągania.
                isDragging = false;

                // Przywrócenie kursora rączki.
                canvas.Cursor = Cursors.Hand;

                // Zwolnienie przechwyconej myszy.
                if (canvas.IsMouseCaptured)
                {
                    canvas.ReleaseMouseCapture();
                }
            }

            // Obsługa ruchu myszy.
            canvas.MouseMove += (sender, e) =>
            {
                // Sprawdzenie, czy trwa przeciąganie.
                if (!isDragging)
                {
                    return;
                }

                // Zakończenie operacji, jeżeli przycisk
                // myszy nie jest już wciśnięty.
                if (e.LeftButton != MouseButtonState.Pressed)
                {
                    StopDragging();
                    return;
                }

                // Pobranie aktualnej pozycji kursora.
                Point currentPosition =
                    e.GetPosition(scrollViewer);

                // Obliczenie różnicy położenia myszy.
                double deltaX =
                    currentPosition.X - dragStart.X;

                double deltaY =
                    currentPosition.Y - dragStart.Y;

                // Przesunięcie obrazu w poziomie.
                scrollViewer.ScrollToHorizontalOffset(
                    dragStartHorizontal - deltaX);

                // Przesunięcie obrazu w pionie.
                scrollViewer.ScrollToVerticalOffset(
                    dragStartVertical - deltaY);
            };

            // Zakończenie przeciągania po puszczeniu przycisku.
            canvas.MouseLeftButtonUp += (sender, e) =>
            {
                if (isDragging)
                {
                    StopDragging();

                    e.Handled = true;
                }
            };

            // Obsługa utraty przechwycenia myszy.
            canvas.LostMouseCapture += (sender, e) =>
            {
                isDragging = false;

                canvas.Cursor = Cursors.Hand;
            };

            // =================================================
            // TWORZENIE PRZYCISKÓW PASKA NARZĘDZI
            // =================================================

            // Lokalna metoda tworząca przyciski.
            // Action reprezentuje operację wykonywaną
            // po kliknięciu przycisku.
            void AddButton(
                string text,
                string tooltip,
                Action action)
            {
                // Utworzenie nowego przycisku.
                Button button = new Button();

                // Ustawienie tekstu i podpowiedzi.
                button.Content = text;
                button.ToolTip = tooltip;

                // Ustawienie wyglądu przycisku.
                button.FontSize = 14;
                button.MinWidth = 32;
                button.MinHeight = 30;
                button.Padding = new Thickness(8, 3, 8, 3);
                button.Margin = new Thickness(3);

                // Podłączenie operacji do zdarzenia Click.
                button.Click += (sender, e) =>
                {
                    action();
                };

                // Dodanie przycisku do paska narzędzi.
                buttons.Children.Add(button);
            }

            // Przycisk pomniejszania obrazu.
            AddButton(
                "−",
                "Pomniejsz obraz",
                () => ChangeZoom(
                    1 / ZoomStep,
                    GetViewportCenter()));

            // Dodanie informacji o aktualnym powiększeniu.
            buttons.Children.Add(zoomText);

            // Przycisk powiększania obrazu.
            AddButton(
                "+",
                "Powiększ obraz",
                () => ChangeZoom(
                    ZoomStep,
                    GetViewportCenter()));

            // Przycisk obracania obrazu w lewo.
            AddButton(
                "↶",
                "Obróć w lewo o 90°",
                () =>
                {
                    rotationAngle =
                        (rotationAngle + 270) % 360;

                    UpdateImageLayout();
                    CenterImage();
                });

            // Przycisk obracania obrazu w prawo.
            AddButton(
                "↷",
                "Obróć w prawo o 90°",
                () =>
                {
                    rotationAngle =
                        (rotationAngle + 90) % 360;

                    UpdateImageLayout();
                    CenterImage();
                });

            // Przycisk dopasowania obrazu do panelu.
            // Zachowuje aktualny kąt obrotu.
            AddButton(
                "Dopasuj",
                "Dopasuj obraz do wielkości panelu",
                () =>
                {
                    zoom = 1.0;

                    UpdateImageLayout();
                    CenterImage();
                });

            // Przycisk przywracający początkowy widok.
            AddButton(
                "Reset",
                "Przywróć powiększenie i obrót",
                () =>
                {
                    zoom = 1.0;
                    rotationAngle = 0;

                    UpdateImageLayout();
                    CenterImage();
                });

            // Automatyczne dopasowanie obrazu
            // po zmianie dostępnej przestrzeni panelu.
            scrollViewer.ScrollChanged += (sender, e) =>
            {
                if (e.ViewportWidthChange != 0 ||
                    e.ViewportHeightChange != 0)
                {
                    UpdateImageLayout();
                }
            };

            // Pierwsze dopasowanie po wyświetleniu panelu.
            root.Loaded += (sender, e) =>
            {
                UpdateImageLayout();
            };

            // Zakończenie przeciągania po zamknięciu podglądu.
            root.Unloaded += (sender, e) =>
            {
                StopDragging();
            };

            // Zwrócenie kompletnego panelu graficznego.
            return root;
        }

        // ====================================================
        // ODCZYT I DEKODOWANIE PLIKU GRAFICZNEGO
        // ====================================================

        // Prywatna metoda odpowiedzialna za odczyt
        // i dekodowanie pliku graficznego.
        private BitmapSource LoadImage(
            string filePath,
            CancellationToken cancellationToken)
        {
            // Sprawdzenie, czy operacja nie została anulowana.
            cancellationToken.ThrowIfCancellationRequested();

            // Otwarcie pliku wyłącznie do odczytu.
            using FileStream stream = new FileStream(
                filePath,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read);

            // Sprawdzenie rozmiaru pliku.
            if (stream.Length > MaxFileSize)
            {
                throw new IOException(
                    "Plik graficzny przekracza " +
                    "dopuszczalny rozmiar 50 MiB.");
            }

            // Utworzenie dekodera obrazu.
            // Dekoder rozpoznaje format danych graficznych.
            // Opóźniamy pełne wczytywanie danych obrazu.
            BitmapDecoder decoder = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.DelayCreation,
                BitmapCacheOption.OnDemand);

            // Sprawdzenie, czy plik zawiera obraz.
            if (decoder.Frames.Count == 0)
            {
                throw new IOException(
                    "Plik nie zawiera obrazu " +
                    "możliwego do wyświetlenia.");
            }

            // Pobranie pierwszej klatki obrazu.
            // W przypadku wielostronicowego TIFF lub GIF
            // wyświetlamy na razie tylko pierwszą klatkę.
            BitmapFrame frame = decoder.Frames[0];

            // Pobranie szerokości i wysokości obrazu.
            int width = frame.PixelWidth;
            int height = frame.PixelHeight;

            // Sprawdzenie poprawności wymiarów obrazu.
            if (width <= 0 || height <= 0)
            {
                throw new IOException(
                    "Obraz posiada nieprawidłowe wymiary.");
            }

            // Obliczenie całkowitej liczby pikseli.
            // Rzutowanie na long zapobiega przepełnieniu int.
            long pixelCount = (long)width * height;

            // Sprawdzenie dopuszczalnej liczby pikseli.
            if (pixelCount > MaxPixelCount)
            {
                throw new IOException(
                    "Rozdzielczość obrazu " +
                    "jest zbyt duża do podglądu.");
            }

            // Sprawdzenie anulowania przed dekodowaniem.
            cancellationToken.ThrowIfCancellationRequested();

            // Konwersja obrazu do jednolitego formatu BGRA32.
            // Każdy piksel zajmuje cztery bajty:
            // niebieski, zielony, czerwony i przezroczystość.
            FormatConvertedBitmap convertedBitmap =
                new FormatConvertedBitmap(
                    frame,
                    PixelFormats.Bgra32,
                    null,
                    0);

            // Obliczenie liczby bajtów w jednym wierszu obrazu.
            int stride = width * 4;

            // Utworzenie tablicy przechowującej piksele.
            byte[] pixels = new byte[stride * height];

            // Skopiowanie danych obrazu do tablicy.
            convertedBitmap.CopyPixels(
                pixels,
                stride,
                0);

            // Sprawdzenie anulowania po dekodowaniu.
            cancellationToken.ThrowIfCancellationRequested();

            // Utworzenie niezależnego obrazu w pamięci.
            // Obraz nie wymaga pozostawienia
            // otwartego strumienia pliku.
            BitmapSource bitmap = BitmapSource.Create(
                width,
                height,
                96,
                96,
                PixelFormats.Bgra32,
                null,
                pixels,
                stride);

            // Zamrożenie obrazu umożliwia jego bezpieczne
            // przekazanie do głównego wątku WPF.
            bitmap.Freeze();

            // Zwrócenie gotowego obrazu.
            return bitmap;
        }
    }
}