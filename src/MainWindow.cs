using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace RobocopyGUI
{
    public class MainWindow : Window
    {
        private RobocopyOptions _options = new RobocopyOptions();
        private readonly RobocopyRunner _runner = new RobocopyRunner();
        private bool _isSyncingUi = false;

        // Batching queue for smooth high-throughput console logging
        private readonly object _logQueueLock = new object();
        private readonly Queue<KeyValuePair<string, LogLevel>> _logQueue = new Queue<KeyValuePair<string, LogLevel>>();
        private readonly DispatcherTimer _uiTimer;
        private readonly StringBuilder _plainLogBuffer = new StringBuilder();
        private const int MaxConsoleParagraphs = 3500;

        // Styles
        private Style _btnStyle;
        private Style _txtStyle;
        private Style _chkStyle;
        private Style _tabStyle;

        // Top controls
        private TextBox _txtSource;
        private TextBox _txtDest;
        private TextBox _txtPatterns;
        private Border _bannerBorder;
        private TextBlock _bannerText;

        // Tabs
        private TabControl _mainTabs;
        private TabItem _tabConsole;

        // Console & Progress controls
        private TextBlock _lblStatusValue;
        private TextBlock _lblElapsedValue;
        private TextBlock _lblFilesValue;
        private TextBlock _lblErrorsValue;
        private TextBlock _lblCurrentFile;
        private TextBlock _lblPercent;
        private ProgressBar _progressBar;
        private RichTextBox _consoleBox;
        private CheckBox _chkAutoScroll;

        // Bottom controls
        private TextBox _txtCommandPreview;
        private Button _btnStart;
        private Button _btnSimulate;
        private Button _btnPause;
        private Button _btnResume;
        private Button _btnStop;
        private Button _btnCopyCmd;
        private TextBlock _lblBottomStatus;
        private ProgressBar _miniProgressBar;

        // --- All Robocopy Option Controls ---
        // Tab 1: Copy & Performance
        private CheckBox _cbS, _cbE, _cbLev, _cbZ, _cbB, _cbZB, _cbJ, _cbEfsRaw;
        private TextBox _tbLev;
        private CheckBox _cbUseCopy, _cbCopyD, _cbCopyA, _cbCopyT, _cbCopyS, _cbCopyO, _cbCopyU, _cbCopyX;
        private CheckBox _cbSec, _cbCopyAll, _cbNoCopy, _cbSecFix, _cbTimFix;
        private CheckBox _cbUseDCopy, _cbDCopyD, _cbDCopyA, _cbDCopyT, _cbDCopyE, _cbDCopyX, _cbNoDCopy;
        private CheckBox _cbPurge, _cbMir, _cbMov, _cbMove;
        private TextBox _tbAddAttr, _tbRemAttr;
        private CheckBox _cbCreate, _cbFat, _cb256, _cbSJ, _cbSL;
        private CheckBox _cbMT, _cbNoOffload, _cbCompress, _cbNoClone;
        private TextBox _tbMT;
        private ComboBox _cmbSparse;

        // Tab 2: File Selection
        private CheckBox _cbA, _cbM;
        private TextBox _tbIA, _tbXA, _tbXF, _tbXD;
        private CheckBox _cbXC, _cbXN, _cbXO, _cbXX, _cbXL, _cbIS, _cbIT, _cbIM;
        private TextBox _tbMax, _tbMin, _tbMaxAge, _tbMinAge, _tbMaxLad, _tbMinLad;
        private CheckBox _cbFFT, _cbDST, _cbXJ, _cbXJD, _cbXJF;

        // Tab 3: Retries, Throttling & Monitoring
        private CheckBox _cbR, _cbW, _cbReg, _cbTbd, _cbLfsm, _cbPF;
        private TextBox _tbR, _tbW, _tbLfsmFloor, _tbIpg, _tbIoMaxSize, _tbIoRate, _tbThreshold;
        private TextBox _tbMon, _tbMot, _tbRH;

        // Tab 4: Logging & Jobs
        private CheckBox _cbL, _cbX, _cbV, _cbTS, _cbFP, _cbBytes, _cbNS, _cbNC, _cbNFL, _cbNDL, _cbNP, _cbEta, _cbNJH, _cbNJS, _cbUnicode;
        private ComboBox _cmbLogMode;
        private TextBox _tbLogFile;
        private CheckBox _cbTee;
        private TextBox _tbJob, _tbSaveJob, _tbExtraArgs;
        private CheckBox _cbQuit, _cbNoSD, _cbNoDD, _cbIF;

        // Panels that are disabled while Robocopy is running
        private readonly List<UIElement> _editableSections = new List<UIElement>();

        public MainWindow()
        {
            Title = "Robocopy GUI — Copia Rápida y Segura para Windows";
            Width = 1140;
            Height = 790;
            MinWidth = 920;
            MinHeight = 660;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = UiHelpers.BgWindow;
            FontFamily = new FontFamily("Segoe UI");

            Resources.MergedDictionaries.Add(UiHelpers.CreateAppResources());
            _btnStyle = (Style)FindResource("ModernButton");
            _txtStyle = (Style)FindResource("ModernTextBox");
            _chkStyle = (Style)FindResource("OptionCheckBox");
            _tabStyle = (Style)FindResource("ModernTabItem");

            BuildLayout();
            SyncOptionsToUi();
            UpdateCommandPreview();
            UpdateRunnerButtons(RunnerState.Idle);

            // Wire runner events
            _runner.StateChanged += OnRunnerStateChanged;
            _runner.OutputReceived += OnRunnerOutput;
            _runner.FileProgressChanged += OnRunnerFileProgress;
            _runner.CurrentFileChanged += OnRunnerCurrentFile;
            _runner.Completed += OnRunnerCompleted;

            _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(75) };
            _uiTimer.Tick += OnUiTimerTick;
            _uiTimer.Start();

            Closing += OnWindowClosing;
        }

        private void BuildLayout()
        {
            var rootGrid = new Grid { Margin = new Thickness(14, 10, 14, 12) };
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 0: Header
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 1: Paths & Presets
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // 2: Tabs
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // 3: Bottom Command + Action Bar

            // Row 0: Header
            var header = BuildHeaderBar();
            Grid.SetRow(header, 0);
            rootGrid.Children.Add(header);

            // Row 1: Paths & Quick Presets
            var pathsCard = BuildPathsAndPresetsCard();
            Grid.SetRow(pathsCard, 1);
            rootGrid.Children.Add(pathsCard);

            // Row 2: Main TabControl
            _mainTabs = new TabControl
            {
                Background = UiHelpers.BgWindow,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 2, 0, 8),
                Padding = new Thickness(0, 8, 0, 0)
            };

            _tabConsole = new TabItem { Header = "📊 Consola y Estado", Style = _tabStyle, Content = BuildConsoleTab() };
            var tabCopy = new TabItem { Header = "📁 Copia y Rendimiento", Style = _tabStyle, Content = BuildCopyTab() };
            var tabSelect = new TabItem { Header = "🔍 Selección y Filtros", Style = _tabStyle, Content = BuildSelectionTab() };
            var tabRetry = new TabItem { Header = "⏱️ Reintentos, Límites y Horario", Style = _tabStyle, Content = BuildRetryTab() };
            var tabLog = new TabItem { Header = "📝 Registro y Trabajos", Style = _tabStyle, Content = BuildLogAndJobTab() };

            _mainTabs.Items.Add(_tabConsole);
            _mainTabs.Items.Add(tabCopy);
            _mainTabs.Items.Add(tabSelect);
            _mainTabs.Items.Add(tabRetry);
            _mainTabs.Items.Add(tabLog);

            Grid.SetRow(_mainTabs, 2);
            rootGrid.Children.Add(_mainTabs);

            // Row 3: Bottom Command Preview & Control Bar
            var bottomBar = BuildBottomControlDock();
            Grid.SetRow(bottomBar, 3);
            rootGrid.Children.Add(bottomBar);

            Content = rootGrid;
        }

        private UIElement BuildHeaderBar()
        {
            var dock = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };

            var titleStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            titleStack.Children.Add(new TextBlock
            {
                Text = "⚡ Robocopy GUI",
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Foreground = UiHelpers.AccentBlue,
                VerticalAlignment = VerticalAlignment.Center
            });
            titleStack.Children.Add(new TextBlock
            {
                Text = "   Copia rápida, segura y completa para Windows",
                FontSize = 12.5,
                Foreground = UiHelpers.TextMuted,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(0, 0, 0, 2)
            });

            bool isAdmin = UiHelpers.IsRunningAsAdmin();
            var adminPill = new Border
            {
                Background = isAdmin ? UiHelpers.BrushFromHex("#DCFCE7") : UiHelpers.BrushFromHex("#E2E8F0"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(12, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                ToolTip = UiHelpers.CreateTooltip(isAdmin
                    ? "Ejecutando como Administrador: todas las opciones de respaldo (/B, /ZB, /COPYALL) están disponibles."
                    : "Ejecutando como usuario estándar. Para /B, /ZB o copiar auditoría/propietarios (/COPYALL), ejecuta el .exe como Administrador."),
                Child = new TextBlock
                {
                    Text = isAdmin ? "🛡️ Administrador" : "👤 Usuario estándar",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = isAdmin ? UiHelpers.AccentGreen : UiHelpers.TextSecondary
                }
            };
            titleStack.Children.Add(adminPill);
            DockPanel.SetDock(titleStack, Dock.Left);
            dock.Children.Add(titleStack);

            var toolsPanel = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnLoad = UiHelpers.CreateStyledButton("📂 Cargar perfil", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Cargar una configuración guardada (.xml).", 110);
            btnLoad.Padding = new Thickness(10, 5, 10, 5);
            btnLoad.FontSize = 12;
            btnLoad.Margin = new Thickness(0, 0, 6, 0);
            btnLoad.Click += OnLoadProfileClick;

            var btnSave = UiHelpers.CreateStyledButton("💾 Guardar perfil", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Guardar todas las rutas y opciones actuales en un archivo (.xml).", 115);
            btnSave.Padding = new Thickness(10, 5, 10, 5);
            btnSave.FontSize = 12;
            btnSave.Margin = new Thickness(0, 0, 6, 0);
            btnSave.Click += OnSaveProfileClick;

            var btnReset = UiHelpers.CreateStyledButton("🔄 Restablecer", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Volver a la configuración segura predeterminada.", 105);
            btnReset.Padding = new Thickness(10, 5, 10, 5);
            btnReset.FontSize = 12;
            btnReset.Click += OnResetClick;

            toolsPanel.Children.Add(btnLoad);
            toolsPanel.Children.Add(btnSave);
            toolsPanel.Children.Add(btnReset);
            _editableSections.Add(toolsPanel);

            DockPanel.SetDock(toolsPanel, Dock.Right);
            dock.Children.Add(toolsPanel);

            return dock;
        }

        private UIElement BuildPathsAndPresetsCard()
        {
            var container = new StackPanel();
            _editableSections.Add(container);

            // Grid for Source, Destination, Patterns
            var pathGrid = new Grid();
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(82) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            pathGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            pathGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            pathGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            pathGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            // Source row
            var lblSrc = new TextBlock { Text = "Origen:", FontWeight = FontWeights.SemiBold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center };
            _txtSource = CreateTextBox("Carpeta de origen que quieres copiar (puedes arrastrar una carpeta aquí).");
            EnableFolderDragDrop(_txtSource);
            var btnSrc = UiHelpers.CreateStyledButton("📁 Examinar...", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Seleccionar carpeta de origen", 108);
            btnSrc.Margin = new Thickness(6, 0, 0, 0);
            btnSrc.Padding = new Thickness(10, 5, 10, 5);
            btnSrc.Click += delegate { PickFolderInto(_txtSource, "Seleccionar carpeta de Origen"); };

            var btnSwap = UiHelpers.CreateStyledButton("⇅ Intercambiar", Brushes.White, UiHelpers.TextSecondary, _btnStyle, "Intercambiar rutas de Origen y Destino", 108);
            btnSwap.Margin = new Thickness(6, 0, 0, 0);
            btnSwap.Padding = new Thickness(8, 5, 8, 5);
            btnSwap.FontSize = 12;
            btnSwap.Click += delegate
            {
                string tmp = _txtSource.Text;
                _txtSource.Text = _txtDest.Text;
                _txtDest.Text = tmp;
            };

            Grid.SetRow(lblSrc, 0); Grid.SetColumn(lblSrc, 0);
            Grid.SetRow(_txtSource, 0); Grid.SetColumn(_txtSource, 1);
            Grid.SetRow(btnSrc, 0); Grid.SetColumn(btnSrc, 2);
            Grid.SetRow(btnSwap, 0); Grid.SetColumn(btnSwap, 3);
            pathGrid.Children.Add(lblSrc);
            pathGrid.Children.Add(_txtSource);
            pathGrid.Children.Add(btnSrc);
            pathGrid.Children.Add(btnSwap);

            // Destination row
            var lblDst = new TextBlock { Text = "Destino:", FontWeight = FontWeights.SemiBold, FontSize = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) };
            _txtDest = CreateTextBox("Carpeta de destino donde se copiarán los archivos (puedes arrastrar una carpeta aquí).");
            _txtDest.Margin = new Thickness(0, 6, 0, 0);
            EnableFolderDragDrop(_txtDest);
            var btnDst = UiHelpers.CreateStyledButton("📁 Examinar...", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Seleccionar carpeta de destino", 108);
            btnDst.Margin = new Thickness(6, 6, 0, 0);
            btnDst.Padding = new Thickness(10, 5, 10, 5);
            btnDst.Click += delegate { PickFolderInto(_txtDest, "Seleccionar carpeta de Destino"); };

            var btnOpenDst = UiHelpers.CreateStyledButton("↗ Abrir", Brushes.White, UiHelpers.TextSecondary, _btnStyle, "Abrir la carpeta de Destino en el Explorador de Windows", 108);
            btnOpenDst.Margin = new Thickness(6, 6, 0, 0);
            btnOpenDst.Padding = new Thickness(8, 5, 8, 5);
            btnOpenDst.FontSize = 12;
            btnOpenDst.Click += delegate { OpenFolderInExplorer(_txtDest.Text); };

            Grid.SetRow(lblDst, 1); Grid.SetColumn(lblDst, 0);
            Grid.SetRow(_txtDest, 1); Grid.SetColumn(_txtDest, 1);
            Grid.SetRow(btnDst, 1); Grid.SetColumn(btnDst, 2);
            Grid.SetRow(btnOpenDst, 1); Grid.SetColumn(btnOpenDst, 3);
            pathGrid.Children.Add(lblDst);
            pathGrid.Children.Add(_txtDest);
            pathGrid.Children.Add(btnDst);
            pathGrid.Children.Add(btnOpenDst);

            // Patterns & Quick Presets row
            var lblPat = new TextBlock { Text = "Archivos:", FontWeight = FontWeights.SemiBold, FontSize = 12.5, Foreground = UiHelpers.TextSecondary, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 7, 0, 0) };
            var patAndPresets = new DockPanel { Margin = new Thickness(0, 7, 0, 0) };
            _txtPatterns = CreateTextBox("Comodines de archivos a copiar (predeterminado: *.*). Ejemplos: *.jpg *.png  o  \"mi archivo.docx\"");
            _txtPatterns.Width = 175;
            DockPanel.SetDock(_txtPatterns, Dock.Left);
            patAndPresets.Children.Add(_txtPatterns);

            var presetPanel = new WrapPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            presetPanel.Children.Add(new TextBlock
            {
                Text = "Modo rápido:",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.TextMuted,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            });

            presetPanel.Children.Add(CreatePresetButton("🛡️ Segura", "safe", UiHelpers.BrushFromHex("#EFF6FF"), UiHelpers.AccentBlue, "Copia estándar segura: subcarpetas vacías (/E), multihilo (/MT:8), fechas de carpetas (/DCOPY:DAT), reintentos limitados (/R:3 /W:5). Nunca borra nada."));
            presetPanel.Children.Add(CreatePresetButton("⚡ Ultra Rápida", "fast", UiHelpers.BrushFromHex("#F0FDF4"), UiHelpers.AccentGreen, "Máxima velocidad para discos locales/SSD y archivos grandes: /E /J (sin búfer) /MT:16 /R:2 /W:3."));
            presetPanel.Children.Add(CreatePresetButton("🔄 Reanudable (Red/USB)", "resumable", UiHelpers.BrushFromHex("#F0FDFA"), UiHelpers.AccentTeal, "Ideal para redes inestables o discos USB: activa /Z (modo reiniciable) + /MT:8 + /R:5 /W:5."));
            presetPanel.Children.Add(CreatePresetButton("🔐 Backup Admin", "backup", UiHelpers.BrushFromHex("#F5F3FF"), UiHelpers.BrushFromHex("#6D28D9"), "Copia completa con seguridad, propietario y auditoría (/E /ZB /COPYALL). Recomendado como Administrador."));
            presetPanel.Children.Add(CreatePresetButton("🪞 Espejo (/MIR ⚠️)", "mirror", UiHelpers.BgDangerCard, UiHelpers.TextDanger, "⚠️ DESTRUCTIVO: hace el destino idéntico al origen (/MIR). ELIMINARÁ archivos en destino que no estén en el origen."));
            presetPanel.Children.Add(CreatePresetButton("📦 Mover (/MOVE ⚠️)", "move", UiHelpers.BgDangerCard, UiHelpers.TextDanger, "⚠️ DESTRUCTIVO: copia y luego ELIMINA archivos y subcarpetas del origen (/E /MOVE)."));

            patAndPresets.Children.Add(presetPanel);

            Grid.SetRow(lblPat, 2); Grid.SetColumn(lblPat, 0);
            Grid.SetRow(patAndPresets, 2); Grid.SetColumn(patAndPresets, 1); Grid.SetColumnSpan(patAndPresets, 3);
            pathGrid.Children.Add(lblPat);
            pathGrid.Children.Add(patAndPresets);

            container.Children.Add(pathGrid);

            // Dynamic Safety Warning Banner
            _bannerBorder = new Border
            {
                Background = UiHelpers.BgWarningBanner,
                BorderBrush = UiHelpers.BorderWarning,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 8, 0, 0),
                Visibility = Visibility.Collapsed
            };
            _bannerText = new TextBlock
            {
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = UiHelpers.TextWarning,
                TextWrapping = TextWrapping.Wrap
            };
            _bannerBorder.Child = _bannerText;
            container.Children.Add(_bannerBorder);

            return new Border
            {
                Background = UiHelpers.BgCard,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(14, 11, 14, 11),
                Margin = new Thickness(0, 0, 0, 8),
                Child = container
            };
        }

        private Button CreatePresetButton(string label, string presetId, SolidColorBrush bg, SolidColorBrush fg, string tooltip)
        {
            var btn = new Button
            {
                Content = label,
                Style = _btnStyle,
                Background = bg,
                Foreground = fg,
                BorderBrush = UiHelpers.BorderSubtle,
                Padding = new Thickness(8, 3, 8, 3),
                FontSize = 11.5,
                Margin = new Thickness(0, 1, 5, 1),
                ToolTip = UiHelpers.CreateTooltip(tooltip)
            };
            btn.Click += delegate
            {
                ReadUiIntoOptions();
                _options.ApplyPreset(presetId);
                SyncOptionsToUi();
                UpdateCommandPreview();
            };
            return btn;
        }

        // =========================================================================
        // TAB 1: CONSOLA Y ESTADO
        // =========================================================================
        private UIElement BuildConsoleTab()
        {
            var grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // KPI cards
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Progress bar + current file
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) }); // Console
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto }); // Console footer tools

            // KPI row
            var kpiGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < 4; i++) kpiGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            kpiGrid.Children.Add(BuildKpiTile(0, "ESTADO", out _lblStatusValue, "Listo", UiHelpers.AccentBlue));
            kpiGrid.Children.Add(BuildKpiTile(1, "TIEMPO TRANSCURRIDO", out _lblElapsedValue, "00:00:00", UiHelpers.TextPrimary));
            kpiGrid.Children.Add(BuildKpiTile(2, "ELEMENTOS DETECTADOS", out _lblFilesValue, "0", UiHelpers.AccentGreen));
            kpiGrid.Children.Add(BuildKpiTile(3, "ERRORES", out _lblErrorsValue, "0", UiHelpers.TextSecondary));
            Grid.SetRow(kpiGrid, 0);
            grid.Children.Add(kpiGrid);

            // Progress bar card
            var progStack = new StackPanel();
            var progTop = new DockPanel { Margin = new Thickness(0, 0, 0, 5) };
            _lblPercent = new TextBlock { Text = "0%", FontWeight = FontWeights.Bold, FontSize = 12.5, Foreground = UiHelpers.AccentBlue };
            DockPanel.SetDock(_lblPercent, Dock.Right);
            progTop.Children.Add(_lblPercent);

            _lblCurrentFile = new TextBlock
            {
                Text = "Selecciona Origen y Destino y pulsa 'Iniciar Copia' o 'Simular (/L)'.",
                FontSize = 12,
                Foreground = UiHelpers.TextSecondary,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 0, 10, 0)
            };
            progTop.Children.Add(_lblCurrentFile);
            progStack.Children.Add(progTop);

            _progressBar = new ProgressBar
            {
                Height = 10,
                Minimum = 0,
                Maximum = 100,
                Value = 0,
                Foreground = UiHelpers.AccentBlue,
                Background = UiHelpers.BrushFromHex("#E2E8F0"),
                BorderThickness = new Thickness(0)
            };
            progStack.Children.Add(_progressBar);

            var progCard = new Border
            {
                Background = UiHelpers.BgCard,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 8, 12, 10),
                Margin = new Thickness(0, 0, 0, 8),
                Child = progStack
            };
            Grid.SetRow(progCard, 1);
            grid.Children.Add(progCard);

            // Console output box
            _consoleBox = new RichTextBox
            {
                IsReadOnly = true,
                Background = UiHelpers.BgConsole,
                Foreground = UiHelpers.BrushFromHex("#E2E8F0"),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                BorderBrush = UiHelpers.AccentSlate,
                BorderThickness = new Thickness(1),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                Padding = new Thickness(8),
                Document = new FlowDocument { PageWidth = 2400, LineHeight = 16 }
            };
            var consoleBorder = new Border
            {
                CornerRadius = new CornerRadius(8),
                ClipToBounds = true,
                BorderBrush = UiHelpers.AccentSlate,
                BorderThickness = new Thickness(1),
                Child = _consoleBox
            };
            Grid.SetRow(consoleBorder, 2);
            grid.Children.Add(consoleBorder);

            // Console footer tools
            var footer = new DockPanel { Margin = new Thickness(0, 6, 0, 0) };
            _chkAutoScroll = new CheckBox
            {
                Content = "Desplazamiento automático (Auto-scroll)",
                IsChecked = true,
                Style = _chkStyle,
                VerticalAlignment = VerticalAlignment.Center
            };
            DockPanel.SetDock(_chkAutoScroll, Dock.Left);
            footer.Children.Add(_chkAutoScroll);

            var rightBtns = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            var btnSaveLog = UiHelpers.CreateStyledButton("💾 Exportar consola...", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Guardar todo el texto de la consola en un archivo .txt", 130);
            btnSaveLog.Padding = new Thickness(9, 4, 9, 4);
            btnSaveLog.FontSize = 11.5;
            btnSaveLog.Margin = new Thickness(0, 0, 6, 0);
            btnSaveLog.Click += OnExportConsoleClick;

            var btnClear = UiHelpers.CreateStyledButton("🧹 Limpiar consola", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Limpiar el historial de la consola", 120);
            btnClear.Padding = new Thickness(9, 4, 9, 4);
            btnClear.FontSize = 11.5;
            btnClear.Click += delegate { ClearConsole(); };

            rightBtns.Children.Add(btnSaveLog);
            rightBtns.Children.Add(btnClear);
            DockPanel.SetDock(rightBtns, Dock.Right);
            footer.Children.Add(rightBtns);

            Grid.SetRow(footer, 3);
            grid.Children.Add(footer);

            return grid;
        }

        private Border BuildKpiTile(int colIndex, string title, out TextBlock valueBlock, string initialValue, SolidColorBrush valueBrush)
        {
            var stack = new StackPanel();
            stack.Children.Add(new TextBlock { Text = title, FontSize = 10.5, FontWeight = FontWeights.Bold, Foreground = UiHelpers.TextMuted });
            valueBlock = new TextBlock { Text = initialValue, FontSize = 15, FontWeight = FontWeights.Bold, Foreground = valueBrush, Margin = new Thickness(0, 2, 0, 0) };
            stack.Children.Add(valueBlock);

            var border = new Border
            {
                Background = UiHelpers.BgCard,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 7, 12, 7),
                Margin = new Thickness(colIndex == 0 ? 0 : 4, 0, colIndex == 3 ? 0 : 4, 0),
                Child = stack
            };
            Grid.SetColumn(border, colIndex);
            return border;
        }

        // =========================================================================
        // TAB 2: COPIA Y RENDIMIENTO (ALL COPY OPTIONS)
        // =========================================================================
        private UIElement BuildCopyTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 6, 0) };
            var mainPanel = new StackPanel();
            _editableSections.Add(mainPanel);

            // 2-column layout
            var twoCol = CreateTwoColumnGrid();
            var left = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            var right = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };

            // Card A: Subdirectories
            var subStack = new StackPanel();
            _cbS = CreateOptionCheck("/S — Copiar subdirectorios (sin vacíos)", "Copia subdirectorios, pero omite las carpetas vacías.", false);
            _cbE = CreateOptionCheck("/E — Copiar subdirectorios (incluidos los vacíos)", "Copia todos los subdirectorios, incluidos los vacíos. Recomendado para copias completas.", false);
            _cbS.Checked += delegate { if (!_isSyncingUi) { _cbE.IsChecked = false; _cbMir.IsChecked = false; } };
            _cbE.Checked += delegate { if (!_isSyncingUi) { _cbS.IsChecked = false; } };

            var levRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
            _cbLev = CreateOptionCheck("/LEV:n — Solo los primeros n niveles:", "Copia únicamente los n niveles superiores del árbol de directorios de origen.", false);
            _tbLev = CreateTextBox("Número de niveles (ej. 2)."); _tbLev.Width = 60;
            levRow.Children.Add(_cbLev);
            levRow.Children.Add(_tbLev);

            subStack.Children.Add(_cbS);
            subStack.Children.Add(_cbE);
            subStack.Children.Add(levRow);
            left.Children.Add(UiHelpers.CreateCard("Subdirectorios y profundidad", null, subStack, false));

            // Card B: Speed & Transfer Mode
            var modeStack = new StackPanel();
            var mtRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            _cbMT = CreateOptionCheck("/MT[:n] — Copia multihilo (1 a 128 hilos):", "Acelera enormemente la copia usando varios hilos en paralelo (predeterminado: 8). Incompatible con /IPG, /EFSRAW y /LFSM.", false);
            _tbMT = CreateTextBox("Número de hilos entre 1 y 128 (recomendado: 8 a 16)."); _tbMT.Width = 58;
            mtRow.Children.Add(_cbMT);
            mtRow.Children.Add(_tbMT);
            modeStack.Children.Add(mtRow);

            _cbJ = CreateOptionCheck("/J — E/S sin búfer (archivos muy grandes)", "Copia mediante E/S no almacenada en el búfer del sistema. Muy recomendable para archivos grandes (> 1 GB) para no saturar la RAM.", false);
            _cbZ = CreateOptionCheck("/Z — Modo reiniciable (reanuda cortes de red)", "Copia en modo reiniciable: si se corta la conexión a mitad de un archivo grande, puede continuar desde el punto de corte. Algo más lento en discos locales.", false);
            _cbB = CreateOptionCheck("/B — Modo de copia de seguridad (Backup)", "Usa privilegios de copia de seguridad para omitir restricciones de permisos ACL. Requiere Administrador.", false);
            _cbZB = CreateOptionCheck("/ZB — Reiniciable; si falla acceso, modo Backup", "Intenta modo reiniciable (/Z) y, si se deniega el acceso, cambia automáticamente a modo copia de seguridad (/B).", false);
            _cbZ.Checked += delegate { if (!_isSyncingUi) { _cbB.IsChecked = false; _cbZB.IsChecked = false; } };
            _cbB.Checked += delegate { if (!_isSyncingUi) { _cbZ.IsChecked = false; _cbZB.IsChecked = false; } };
            _cbZB.Checked += delegate { if (!_isSyncingUi) { _cbZ.IsChecked = false; _cbB.IsChecked = false; } };

            _cbEfsRaw = CreateOptionCheck("/EFSRAW — Copiar cifrados en modo EFS RAW", "Copia todos los archivos cifrados NTFS en modo EFS RAW sin descifrarlos. Incompatible con /MT y /LFSM.", false);
            _cbNoOffload = CreateOptionCheck("/NOOFFLOAD — Sin descarga de copia (ODX)", "Copia archivos sin usar el mecanismo de descarga de copia (Offloaded Data Transfers) de Windows.", false);
            _cbCompress = CreateOptionCheck("/COMPRESS — Solicitar compresión de red SMB", "Solicita compresión de red durante transferencias SMB (Windows 10/11 / Server) si el servidor lo soporta.", false);
            _cbNoClone = CreateOptionCheck("/NOCLONE — No clonar bloques (ReFS)", "Indica a Robocopy que no intente clonar bloques como optimización en volúmenes ReFS.", false);

            var sparseRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            sparseRow.Children.Add(new TextBlock { Text = "/SPARSE (archivos dispersos):", FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            _cmbSparse = new ComboBox { Width = 170, FontSize = 12 };
            _cmbSparse.Items.Add(new ComboBoxItem { Content = "No especificar", Tag = "" });
            _cmbSparse.Items.Add(new ComboBoxItem { Content = "/SPARSE (habilitar)", Tag = "DEFAULT" });
            _cmbSparse.Items.Add(new ComboBoxItem { Content = "/SPARSE:Y (mantener)", Tag = "Y" });
            _cmbSparse.Items.Add(new ComboBoxItem { Content = "/SPARSE:N (desactivar)", Tag = "N" });
            _cmbSparse.SelectedIndex = 0;
            _cmbSparse.SelectionChanged += OnOptionChanged;
            _cmbSparse.ToolTip = UiHelpers.CreateTooltip("Habilita o deshabilita la retención del estado disperso (sparse) durante la copia.");
            sparseRow.Children.Add(_cmbSparse);

            modeStack.Children.Add(_cbJ);
            modeStack.Children.Add(_cbZ);
            modeStack.Children.Add(_cbB);
            modeStack.Children.Add(_cbZB);
            modeStack.Children.Add(_cbEfsRaw);
            modeStack.Children.Add(_cbNoOffload);
            modeStack.Children.Add(_cbCompress);
            modeStack.Children.Add(_cbNoClone);
            modeStack.Children.Add(sparseRow);
            left.Children.Add(UiHelpers.CreateCard("Rendimiento y modo de transferencia", null, modeStack, false));

            // Card C: Structure, Links & Post-Copy Attributes
            var extraCopyStack = new StackPanel();
            _cbSJ = CreateOptionCheck("/SJ — Copiar uniones (junctions) como uniones", "Copia los puntos de unión de directorios como uniones, en lugar de copiar el contenido al que apuntan.", false);
            _cbSL = CreateOptionCheck("/SL — Copiar vínculos simbólicos como vínculos", "Copia los enlaces simbólicos como enlaces en lugar de copiar el destino al que apuntan.", false);
            _cbCreate = CreateOptionCheck("/CREATE — Solo crear carpetas y archivos de 0 bytes", "⚠️ Crea únicamente la estructura de carpetas y archivos vacíos de longitud cero (no copia datos).", true);
            _cbFat = CreateOptionCheck("/FAT — Crear nombres de archivo FAT 8.3", "Crea los archivos de destino utilizando solo nombres cortos FAT 8.3.", false);
            _cb256 = CreateOptionCheck("/256 — Desactivar rutas muy largas (> 256 caract.)", "Desactiva la compatibilidad integrada de Robocopy con rutas de más de 256 caracteres.", false);

            _tbAddAttr = CreateTextBox("Atributos a agregar a los archivos copiados: R A S H C N E T");
            _tbRemAttr = CreateTextBox("Atributos a quitar de los archivos copiados: R A S H C N E T O");

            extraCopyStack.Children.Add(_cbSJ);
            extraCopyStack.Children.Add(_cbSL);
            extraCopyStack.Children.Add(_cbCreate);
            extraCopyStack.Children.Add(_cbFat);
            extraCopyStack.Children.Add(_cb256);
            extraCopyStack.Children.Add(BuildAttributePicker("/A+: Agregar atributos:", _tbAddAttr, "RASHCNET"));
            extraCopyStack.Children.Add(BuildAttributePicker("/A-: Quitar atributos:", _tbRemAttr, "RASHCNETO"));
            left.Children.Add(UiHelpers.CreateCard("Vínculos, compatibilidad y atributos post-copia", null, extraCopyStack, false));

            // RIGHT COLUMN
            // Card D: Destructive Operations (Red Highlighted Card!)
            var dangerStack = new StackPanel();
            _cbMir = CreateOptionCheck("/MIR — Reflejar árbol completo (/E + /PURGE)", "⚠️ PELIGRO: Sincronización espejo. Elimina en el Destino cualquier archivo o carpeta que no exista en el Origen.", true);
            _cbPurge = CreateOptionCheck("/PURGE — Eliminar en destino lo que no exista en origen", "⚠️ PELIGRO: Borra archivos y carpetas del Destino que ya no estén en el Origen.", true);
            _cbMov = CreateOptionCheck("/MOV — Mover archivos (elimina origen tras copiar)", "⚠️ PELIGRO: Elimina los archivos del Origen después de copiarlos correctamente.", true);
            _cbMove = CreateOptionCheck("/MOVE — Mover archivos y carpetas (elimina origen)", "⚠️ PELIGRO: Elimina archivos y directorios del Origen después de copiarlos.", true);

            _cbMir.Checked += delegate { if (!_isSyncingUi) { _cbS.IsChecked = false; _cbE.IsChecked = true; _cbPurge.IsChecked = true; } };
            _cbMir.Unchecked += delegate { if (!_isSyncingUi) { _cbPurge.IsChecked = false; } };
            _cbMov.Checked += delegate { if (!_isSyncingUi) { _cbMove.IsChecked = false; } };
            _cbMove.Checked += delegate { if (!_isSyncingUi) { _cbMov.IsChecked = false; } };

            dangerStack.Children.Add(_cbMir);
            dangerStack.Children.Add(_cbPurge);
            dangerStack.Children.Add(_cbMov);
            dangerStack.Children.Add(_cbMove);
            right.Children.Add(UiHelpers.CreateCard("⚠️ Opciones destructivas (eliminación de archivos)", "La aplicación pedirá confirmación explícita antes de ejecutar cualquiera de estas opciones.", dangerStack, true));

            // Card E: File Metadata (/COPY:...)
            var copyMetaStack = new StackPanel();
            _cbUseCopy = CreateOptionCheck("/COPY:marcas — Elegir qué copiar de los archivos:", "Personaliza qué información se copia para cada archivo (predeterminado en Robocopy: DAT).", false);
            var copyFlagsWrap = new WrapPanel { Margin = new Thickness(20, 2, 0, 6) };
            _cbCopyD = CreateOptionCheck("D (Datos)", "D = Datos del archivo", false);
            _cbCopyA = CreateOptionCheck("A (Atributos)", "A = Atributos del archivo", false);
            _cbCopyT = CreateOptionCheck("T (Fechas)", "T = Marcas de tiempo (Timestamps)", false);
            _cbCopyS = CreateOptionCheck("S (Seguridad ACL)", "S = Permisos NTFS (ACL)", false);
            _cbCopyO = CreateOptionCheck("O (Propietario)", "O = Información de propietario", false);
            _cbCopyU = CreateOptionCheck("U (Auditoría)", "U = Información de auditoría", false);
            _cbCopyX = CreateOptionCheck("X (Omitir ADS)", "X = Omitir flujos de datos alternativos (ignorado con /B o /ZB)", false);
            copyFlagsWrap.Children.Add(_cbCopyD); copyFlagsWrap.Children.Add(_cbCopyA); copyFlagsWrap.Children.Add(_cbCopyT);
            copyFlagsWrap.Children.Add(_cbCopyS); copyFlagsWrap.Children.Add(_cbCopyO); copyFlagsWrap.Children.Add(_cbCopyU); copyFlagsWrap.Children.Add(_cbCopyX);

            _cbSec = CreateOptionCheck("/SEC — Copiar con seguridad (/COPY:DATS)", "Equivalente a /COPY:DATS (copia datos, atributos, fechas y permisos ACL NTFS).", false);
            _cbCopyAll = CreateOptionCheck("/COPYALL — Copiar toda la información (/COPY:DATSOU)", "Equivalente a /COPY:DATSOU (copia todo, incluyendo seguridad, propietario y auditoría).", false);
            _cbNoCopy = CreateOptionCheck("/NOCOPY — No copiar información del archivo", "No copia datos ni metadatos de archivo (útil combinado con /PURGE).", false);
            _cbSecFix = CreateOptionCheck("/SECFIX — Corregir seguridad incluso en omitidos", "Actualiza los permisos NTFS de todos los archivos, incluso los que se omiten por ser iguales.", false);
            _cbTimFix = CreateOptionCheck("/TIMFIX — Corregir marcas de tiempo incluso en omitidos", "Actualiza las fechas/horas de todos los archivos, incluso los omitidos.", false);

            _cbUseCopy.Checked += delegate { if (!_isSyncingUi) { _cbSec.IsChecked = false; _cbCopyAll.IsChecked = false; _cbNoCopy.IsChecked = false; } };
            _cbSec.Checked += delegate { if (!_isSyncingUi) { _cbUseCopy.IsChecked = false; _cbCopyAll.IsChecked = false; _cbNoCopy.IsChecked = false; } };
            _cbCopyAll.Checked += delegate { if (!_isSyncingUi) { _cbUseCopy.IsChecked = false; _cbSec.IsChecked = false; _cbNoCopy.IsChecked = false; } };
            _cbNoCopy.Checked += delegate { if (!_isSyncingUi) { _cbUseCopy.IsChecked = false; _cbSec.IsChecked = false; _cbCopyAll.IsChecked = false; } };

            copyMetaStack.Children.Add(_cbUseCopy);
            copyMetaStack.Children.Add(copyFlagsWrap);
            copyMetaStack.Children.Add(_cbSec);
            copyMetaStack.Children.Add(_cbCopyAll);
            copyMetaStack.Children.Add(_cbNoCopy);
            copyMetaStack.Children.Add(_cbSecFix);
            copyMetaStack.Children.Add(_cbTimFix);
            right.Children.Add(UiHelpers.CreateCard("Metadatos de archivos (/COPY)", null, copyMetaStack, false));

            // Card F: Directory Metadata (/DCOPY:...)
            var dcopyStack = new StackPanel();
            _cbUseDCopy = CreateOptionCheck("/DCOPY:marcas — Qué copiar de los directorios:", "Personaliza los metadatos de carpetas (predeterminado en Robocopy: DA; añadir T conserva la fecha original de las carpetas).", false);
            var dcopyWrap = new WrapPanel { Margin = new Thickness(20, 2, 0, 6) };
            _cbDCopyD = CreateOptionCheck("D (Datos)", "D = Datos de directorio", false);
            _cbDCopyA = CreateOptionCheck("A (Atributos)", "A = Atributos de directorio", false);
            _cbDCopyT = CreateOptionCheck("T (Fechas)", "T = Marcas de tiempo de directorio", false);
            _cbDCopyE = CreateOptionCheck("E (Atrib. ext.)", "E = Atributos extendidos (EA)", false);
            _cbDCopyX = CreateOptionCheck("X (Omitir ADS)", "X = Omitir flujos de datos alternativos", false);
            dcopyWrap.Children.Add(_cbDCopyD); dcopyWrap.Children.Add(_cbDCopyA); dcopyWrap.Children.Add(_cbDCopyT);
            dcopyWrap.Children.Add(_cbDCopyE); dcopyWrap.Children.Add(_cbDCopyX);

            _cbNoDCopy = CreateOptionCheck("/NODCOPY — No copiar información de directorios", "Desactiva el copiado de metadatos de directorios.", false);
            _cbUseDCopy.Checked += delegate { if (!_isSyncingUi) _cbNoDCopy.IsChecked = false; };
            _cbNoDCopy.Checked += delegate { if (!_isSyncingUi) _cbUseDCopy.IsChecked = false; };

            dcopyStack.Children.Add(_cbUseDCopy);
            dcopyStack.Children.Add(dcopyWrap);
            dcopyStack.Children.Add(_cbNoDCopy);
            right.Children.Add(UiHelpers.CreateCard("Metadatos de directorios (/DCOPY)", null, dcopyStack, false));

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            twoCol.Children.Add(left);
            twoCol.Children.Add(right);
            mainPanel.Children.Add(twoCol);

            scroll.Content = mainPanel;
            return scroll;
        }

        // =========================================================================
        // TAB 3: SELECCIÓN Y FILTROS (ALL SELECTION OPTIONS)
        // =========================================================================
        private UIElement BuildSelectionTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 6, 0) };
            var mainPanel = new StackPanel();
            _editableSections.Add(mainPanel);

            var twoCol = CreateTwoColumnGrid();
            var left = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            var right = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };

            // Exclusions (/XF, /XD)
            var exclStack = new StackPanel();
            _tbXF = CreateTextBox("Separados por espacios (usa comillas si contienen espacios). Ej: *.tmp *.bak Thumbs.db \"archivo prueba.txt\"");
            _tbXD = CreateTextBox("Separados por espacios (usa comillas si contienen espacios). Ej: node_modules .git \"System Volume Information\"");
            exclStack.Children.Add(new TextBlock { Text = "/XF — Excluir archivos (nombres, rutas o comodines):", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 3) });
            exclStack.Children.Add(_tbXF);
            exclStack.Children.Add(new TextBlock { Text = "/XD — Excluir directorios (nombres o rutas):", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 8, 0, 3) });
            exclStack.Children.Add(_tbXD);
            left.Children.Add(UiHelpers.CreateCard("Exclusión de archivos y carpetas (/XF, /XD)", "Separa múltiples elementos con espacios; usa comillas dobles si un nombre tiene espacios.", exclStack, false));

            // Attributes (/A, /M, /IA, /XA)
            var attrStack = new StackPanel();
            _cbA = CreateOptionCheck("/A — Solo archivos con atributo Archivo (Archive)", "Copia únicamente los archivos que tienen activado el atributo Archivo (A).", false);
            _cbM = CreateOptionCheck("/M — Solo atributo Archivo y restablecerlo", "⚠️ Copia solo archivos con el atributo Archivo (A) y luego QUITA dicho atributo en el origen.", true);
            _cbA.Checked += delegate { if (!_isSyncingUi) _cbM.IsChecked = false; };
            _cbM.Checked += delegate { if (!_isSyncingUi) _cbA.IsChecked = false; };

            _tbIA = CreateTextBox("Incluir solo archivos con alguno de estos atributos: RASHCNETO");
            _tbXA = CreateTextBox("Excluir archivos con alguno de estos atributos: RASHCNETO (ej. SH para ocultar Sistema y Ocultos)");
            attrStack.Children.Add(_cbA);
            attrStack.Children.Add(_cbM);
            attrStack.Children.Add(BuildAttributePicker("/IA: Incluir atributos:", _tbIA, "RASHCNETO"));
            attrStack.Children.Add(BuildAttributePicker("/XA: Excluir atributos:", _tbXA, "RASHCNETO"));
            left.Children.Add(UiHelpers.CreateCard("Filtros por atributos de archivo", null, attrStack, false));

            // Time & Junction Exclusions
            var tjStack = new StackPanel();
            _cbFFT = CreateOptionCheck("/FFT — Asumir tiempos FAT (granularidad 2 s)", "Muy útil al copiar a unidades USB (FAT32/exFAT) o NAS Linux/Samba para evitar recopias falsas por diferencias de milisegundos.", false);
            _cbDST = CreateOptionCheck("/DST — Compensar diferencias de 1 h (horario verano)", "Compensa diferencias horarias de una hora debidas al cambio de horario de verano (DST).", false);
            _cbXJ = CreateOptionCheck("/XJ — Excluir todos los vínculos simbólicos y uniones", "Evita seguir enlaces simbólicos y puntos de unión (previene bucles infinitos en perfiles de Windows).", false);
            _cbXJD = CreateOptionCheck("/XJD — Excluir uniones y vínculos de directorios", "Excluye puntos de unión y enlaces simbólicos solo para directorios.", false);
            _cbXJF = CreateOptionCheck("/XJF — Excluir vínculos simbólicos de archivos", "Excluye enlaces simbólicos solo para archivos.", false);
            _cbXJ.Checked += delegate { if (!_isSyncingUi) { _cbXJD.IsChecked = false; _cbXJF.IsChecked = false; } };
            _cbXJD.Checked += delegate { if (!_isSyncingUi) _cbXJ.IsChecked = false; };
            _cbXJF.Checked += delegate { if (!_isSyncingUi) _cbXJ.IsChecked = false; };

            tjStack.Children.Add(_cbFFT);
            tjStack.Children.Add(_cbDST);
            tjStack.Children.Add(_cbXJ);
            tjStack.Children.Add(_cbXJD);
            tjStack.Children.Add(_cbXJF);
            left.Children.Add(UiHelpers.CreateCard("Tiempos de archivo y exclusión de vínculos", null, tjStack, false));

            // RIGHT COLUMN
            // File Classification (/XC, /XN, /XO, /XX, /XL, /IS, /IT, /IM)
            var classStack = new StackPanel();
            _cbXO = CreateOptionCheck("/XO — Excluir archivos más antiguos (no sobrescribir más nuevos)", "No sobrescribe archivos en el Destino si el del Destino es más reciente que el del Origen.", false);
            _cbXN = CreateOptionCheck("/XN — Excluir archivos más recientes", "Omite archivos del Origen que sean más recientes que los del Destino.", false);
            _cbXC = CreateOptionCheck("/XC — Excluir archivos cambiados (mismo nombre/fecha, distinto tamaño)", "Excluye archivos clasificados como 'Cambiados'.", false);
            _cbXX = CreateOptionCheck("/XX — Excluir archivos y directorios extra", "Impide que Robocopy informe o actúe sobre archivos/carpetas que solo existen en el Destino.", false);
            _cbXL = CreateOptionCheck("/XL — Excluir archivos y directorios solos (lonely)", "Solo actualiza archivos que YA existen en el Destino; no copia archivos nuevos.", false);
            _cbIS = CreateOptionCheck("/IS — Incluir archivos iguales (forzar recopia)", "Incluye y vuelve a copiar archivos aunque tengan exactamente el mismo nombre, tamaño y fecha.", false);
            _cbIT = CreateOptionCheck("/IT — Incluir archivos modificados (tweaked)", "Incluye archivos con mismos datos/fecha pero atributos distintos.", false);
            _cbIM = CreateOptionCheck("/IM — Incluir archivos modificados (hora de cambio NTFS)", "Incluye archivos con distinta hora de cambio (change time) en sistemas NTFS aunque sean iguales.", false);

            classStack.Children.Add(_cbXO);
            classStack.Children.Add(_cbXN);
            classStack.Children.Add(_cbXC);
            classStack.Children.Add(_cbXX);
            classStack.Children.Add(_cbXL);
            classStack.Children.Add(_cbIS);
            classStack.Children.Add(_cbIT);
            classStack.Children.Add(_cbIM);
            right.Children.Add(UiHelpers.CreateCard("Reglas de comparación de archivos", "Controla cómo decide Robocopy incluir u omitir archivos existentes.", classStack, false));

            // Size & Age Filters
            var sizeAgeGrid = new Grid();
            sizeAgeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            sizeAgeGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _tbMax = CreateTextBox("Bytes (ej. 104857600 para 100 MB)");
            _tbMin = CreateTextBox("Bytes (ej. 1024 para 1 KB)");
            _tbMaxAge = CreateTextBox("Días (<1900) o fecha AAAAMMDD (ej. 30 o 20260101)");
            _tbMinAge = CreateTextBox("Días (<1900) o fecha AAAAMMDD");
            _tbMaxLad = CreateTextBox("Días (<1900) o fecha AAAAMMDD");
            _tbMinLad = CreateTextBox("Días (<1900) o fecha AAAAMMDD");

            AddFormRow(sizeAgeGrid, 0, "/MAX:n — Tamaño máx. (bytes):", _tbMax, "Excluye archivos más grandes que n bytes.");
            AddFormRow(sizeAgeGrid, 1, "/MIN:n — Tamaño mín. (bytes):", _tbMin, "Excluye archivos más pequeños que n bytes.");
            AddFormRow(sizeAgeGrid, 2, "/MAXAGE:n — Antigüedad máx.:", _tbMaxAge, "Excluye archivos más antiguos que n días (si n < 1900) o fecha AAAAMMDD.");
            AddFormRow(sizeAgeGrid, 3, "/MINAGE:n — Antigüedad mín.:", _tbMinAge, "Excluye archivos más nuevos que n días (si n < 1900) o fecha AAAAMMDD.");
            AddFormRow(sizeAgeGrid, 4, "/MAXLAD:n — Últ. acceso máx.:", _tbMaxLad, "Excluye archivos no accedidos desde n (días o AAAAMMDD).");
            AddFormRow(sizeAgeGrid, 5, "/MINLAD:n — Últ. acceso mín.:", _tbMinLad, "Excluye archivos accedidos desde n (días o AAAAMMDD).");

            right.Children.Add(UiHelpers.CreateCard("Filtros por tamaño y fechas", "Para fechas: si n < 1900 indica número de días; si es >= 1900 indica fecha AAAAMMDD.", sizeAgeGrid, false));

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            twoCol.Children.Add(left);
            twoCol.Children.Add(right);
            mainPanel.Children.Add(twoCol);

            scroll.Content = mainPanel;
            return scroll;
        }

        // =========================================================================
        // TAB 4: REINTENTOS, LÍMITES Y HORARIO
        // =========================================================================
        private UIElement BuildRetryTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 6, 0) };
            var mainPanel = new StackPanel();
            _editableSections.Add(mainPanel);

            var twoCol = CreateTwoColumnGrid();
            var left = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            var right = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };

            // Retries Card
            var retryStack = new StackPanel();
            var rRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            _cbR = CreateOptionCheck("/R:n — Número de reintentos en error:", "Por defecto en Windows Robocopy reintenta 1.000.000 de veces. Esta app recomienda usar 3 para evitar bloqueos infinitos.", false);
            _tbR = CreateTextBox("Número de reintentos (ej. 3). 0 = no reintentar."); _tbR.Width = 75;
            rRow.Children.Add(_cbR); rRow.Children.Add(_tbR);

            var wRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 4) };
            _cbW = CreateOptionCheck("/W:n — Espera entre reintentos (seg):", "Segundos de espera entre reintentos (predeterminado en Robocopy: 30 s; recomendado: 5 s).", false);
            _tbW = CreateTextBox("Segundos de espera (ej. 5)."); _tbW.Width = 75;
            wRow.Children.Add(_cbW); wRow.Children.Add(_tbW);

            _cbTbd = CreateOptionCheck("/TBD — Esperar a que se definan recursos de red (error 67)", "Reintenta si un recurso compartido de red aún no está disponible.", false);
            _cbReg = CreateOptionCheck("/REG — Guardar /R y /W en el Registro de Windows", "⚠️ Modifica el Registro de Windows para hacer permanentes los valores de /R y /W como predeterminados del sistema.", true);

            retryStack.Children.Add(rRow);
            retryStack.Children.Add(wRow);
            retryStack.Children.Add(_cbTbd);
            retryStack.Children.Add(_cbReg);
            left.Children.Add(UiHelpers.CreateCard("Opciones de reintento", "Evita que la copia se quede colgada en archivos bloqueados por otro programa.", retryStack, false));

            // Low Free Space & Bandwidth / IO Throttling
            var throttleStack = new StackPanel();
            var lfsmRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 2, 0, 6) };
            _cbLfsm = CreateOptionCheck("/LFSM[:n[KMG]] — Modo de poco espacio libre:", "Pausa automáticamente si el espacio libre en el destino cae por debajo del suelo indicado (por defecto 10% del volumen). Incompatible con /MT y /EFSRAW.", false);
            _tbLfsmFloor = CreateTextBox("Opcional: ej. 10G, 500M, 1024K (vacío = 10% del disco)"); _tbLfsmFloor.Width = 100;
            lfsmRow.Children.Add(_cbLfsm); lfsmRow.Children.Add(_tbLfsmFloor);
            throttleStack.Children.Add(lfsmRow);

            var ioGrid = new Grid();
            ioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            ioGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _tbIpg = CreateTextBox("Milisegundos (ej. 50). Incompatible con /MT.");
            _tbIoMaxSize = CreateTextBox("Ej: 64K, 1M (tamaño máx. por ciclo E/S)");
            _tbIoRate = CreateTextBox("Ej: 50M, 100M (tasa máx. bytes/seg)");
            _tbThreshold = CreateTextBox("Ej: 10M (solo limitar archivos mayores que esto)");

            AddFormRow(ioGrid, 0, "/IPG:n — Intervalo paquetes (ms):", _tbIpg, "Añade una pausa de n ms entre paquetes para no saturar redes lentas. Incompatible con /MT.");
            AddFormRow(ioGrid, 1, "/IoMaxSize:n[KMG] — Máx. E/S:", _tbIoMaxSize, "Tamaño máximo de E/S por ciclo de lectura/escritura (sufijos K, M, G).");
            AddFormRow(ioGrid, 2, "/IoRate:n[KMG] — Tasa E/S (/s):", _tbIoRate, "Limita la velocidad de transferencia a n bytes/segundo (ej. 50M = 50 MB/s).");
            AddFormRow(ioGrid, 3, "/Threshold:n[KMG] — Umbral:", _tbThreshold, "Tamaño mínimo de archivo a partir del cual se aplica la limitación de E/S.");

            throttleStack.Children.Add(ioGrid);
            left.Children.Add(UiHelpers.CreateCard("Espacio libre y limitación de velocidad / E/S", "Controla el uso de disco y ancho de banda para no ralentizar el equipo.", throttleStack, false));

            // RIGHT COLUMN: Monitoring & Run Hours
            var monGrid = new Grid();
            monGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(220) });
            monGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _tbMon = CreateTextBox("Nº de cambios (ej. 5). Deja Robocopy vigilando el origen.");
            _tbMot = CreateTextBox("Minutos (ej. 10). Re-ejecuta si hubo cambios.");
            _tbRH = CreateTextBox("Formato HHMM-HHMM (ej. 2200-0600)");

            AddFormRow(monGrid, 0, "/MON:n — Supervisar (cambios):", _tbMon, "Supervisa el origen y vuelve a ejecutar cuando se detectan más de n cambios.");
            AddFormRow(monGrid, 1, "/MOT:m — Supervisar (minutos):", _tbMot, "Supervisa el origen y vuelve a ejecutar cada m minutos si hubo cambios.");
            AddFormRow(monGrid, 2, "/RH:hhmm-hhmm — Horario:", _tbRH, "Franja horaria en la que pueden iniciarse nuevas copias (formato 24 h: HHMM-HHMM).");

            var monStack = new StackPanel();
            monStack.Children.Add(monGrid);
            _cbPF = CreateOptionCheck("/PF — Comprobar horario (/RH) por archivo (no por ronda)", "Verifica las horas de ejecución antes de cada archivo individual en lugar de hacerlo solo una vez por ronda.", false);
            _cbPF.Margin = new Thickness(0, 8, 0, 0);
            monStack.Children.Add(_cbPF);

            right.Children.Add(UiHelpers.CreateCard("Supervisión continua y horario de ejecución", "Permite que Robocopy vigile cambios automáticamente o solo copie en horario nocturno.", monStack, false));

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            twoCol.Children.Add(left);
            twoCol.Children.Add(right);
            mainPanel.Children.Add(twoCol);

            scroll.Content = mainPanel;
            return scroll;
        }

        // =========================================================================
        // TAB 5: REGISTRO Y TRABAJOS (ALL LOGGING & JOB OPTIONS)
        // =========================================================================
        private UIElement BuildLogAndJobTab()
        {
            var scroll = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(0, 0, 6, 0) };
            var mainPanel = new StackPanel();
            _editableSections.Add(mainPanel);

            var twoCol = CreateTwoColumnGrid();
            var left = new StackPanel { Margin = new Thickness(0, 0, 6, 0) };
            var right = new StackPanel { Margin = new Thickness(6, 0, 0, 0) };

            // Output detail switches
            var detailGrid = new Grid();
            detailGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            detailGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            var colA = new StackPanel();
            var colB = new StackPanel();

            _cbL = CreateOptionCheck("/L — Solo listar (Simulación)", "No copia, no cambia fechas ni elimina archivos; solo muestra qué haría.", false);
            _cbX = CreateOptionCheck("/X — Informar de todos los extra", "Informa de todos los archivos extra en destino, no solo los seleccionados.", false);
            _cbV = CreateOptionCheck("/V — Salida detallada (Verbose)", "Muestra información detallada, incluyendo archivos omitidos.", false);
            _cbTS = CreateOptionCheck("/TS — Incluir fecha/hora origen", "Incluye la marca de tiempo del archivo de origen en cada línea.", false);
            _cbFP = CreateOptionCheck("/FP — Incluir ruta completa", "Muestra la ruta completa de cada archivo en la salida.", false);
            _cbBytes = CreateOptionCheck("/BYTES — Tamaños en bytes", "Imprime todos los tamaños de archivo exactamente en bytes.", false);
            _cbEta = CreateOptionCheck("/ETA — Mostrar tiempo estimado", "Muestra el tiempo estimado de finalización (ETA) para archivos copiados.", false);
            _cbUnicode = CreateOptionCheck("/UNICODE — Salida en UNICODE", "Muestra la salida de consola en formato UNICODE (UTF-16).", false);

            _cbNS = CreateOptionCheck("/NS — Sin tamaños de archivo", "Oculta los tamaños de archivo en la salida.", false);
            _cbNC = CreateOptionCheck("/NC — Sin clases de archivo", "Oculta la clase del archivo (Nuevo, Más reciente, etc.).", false);
            _cbNFL = CreateOptionCheck("/NFL — Sin lista de archivos", "No registra nombres de archivos (acelera copias con millones de archivos).", false);
            _cbNDL = CreateOptionCheck("/NDL — Sin lista de directorios", "No registra nombres de directorios.", false);
            _cbNP = CreateOptionCheck("/NP — Sin porcentaje de progreso", "No muestra el porcentaje copiado (útil para archivos de log limpios).", false);
            _cbNJH = CreateOptionCheck("/NJH — Sin encabezado de trabajo", "Omite el bloque de cabecera inicial de Robocopy.", false);
            _cbNJS = CreateOptionCheck("/NJS — Sin resumen de trabajo", "Omite la tabla de resumen final de Robocopy.", false);

            colA.Children.Add(_cbL); colA.Children.Add(_cbX); colA.Children.Add(_cbV); colA.Children.Add(_cbTS);
            colA.Children.Add(_cbFP); colA.Children.Add(_cbBytes); colA.Children.Add(_cbEta); colA.Children.Add(_cbUnicode);

            colB.Children.Add(_cbNS); colB.Children.Add(_cbNC); colB.Children.Add(_cbNFL); colB.Children.Add(_cbNDL);
            colB.Children.Add(_cbNP); colB.Children.Add(_cbNJH); colB.Children.Add(_cbNJS);

            Grid.SetColumn(colA, 0); Grid.SetColumn(colB, 1);
            detailGrid.Children.Add(colA); detailGrid.Children.Add(colB);
            left.Children.Add(UiHelpers.CreateCard("Nivel de detalle en salida", null, detailGrid, false));

            // Log File Card
            var logStack = new StackPanel();
            var modeRow = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            modeRow.Children.Add(new TextBlock { Text = "Modo de archivo de log:", FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            _cmbLogMode = new ComboBox { Width = 240, FontSize = 12 };
            _cmbLogMode.Items.Add(new ComboBoxItem { Content = "No escribir archivo de log", Tag = "" });
            _cmbLogMode.Items.Add(new ComboBoxItem { Content = "/LOG:archivo (Sobrescribir ANSI)", Tag = "LOG" });
            _cmbLogMode.Items.Add(new ComboBoxItem { Content = "/LOG+:archivo (Anexar ANSI)", Tag = "LOG+" });
            _cmbLogMode.Items.Add(new ComboBoxItem { Content = "/UNILOG:archivo (Sobrescribir UNICODE)", Tag = "UNILOG" });
            _cmbLogMode.Items.Add(new ComboBoxItem { Content = "/UNILOG+:archivo (Anexar UNICODE)", Tag = "UNILOG+" });
            _cmbLogMode.SelectedIndex = 0;
            _cmbLogMode.SelectionChanged += OnOptionChanged;
            modeRow.Children.Add(_cmbLogMode);
            logStack.Children.Add(modeRow);

            var fileRow = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            var btnPickLog = UiHelpers.CreateStyledButton("Examinar...", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Elegir ubicación del archivo de log", 90);
            btnPickLog.Padding = new Thickness(8, 4, 8, 4);
            btnPickLog.FontSize = 12;
            btnPickLog.Margin = new Thickness(6, 0, 0, 0);
            btnPickLog.Click += OnBrowseLogFileClick;
            DockPanel.SetDock(btnPickLog, Dock.Right);
            fileRow.Children.Add(btnPickLog);

            _tbLogFile = CreateTextBox("Ruta del archivo de registro (ej. C:\\Logs\\copia.log)");
            fileRow.Children.Add(_tbLogFile);
            logStack.Children.Add(fileRow);

            _cbTee = CreateOptionCheck("/TEE — Mostrar en consola Y guardar en archivo de registro", "Recomendado al usar /LOG o /UNILOG para poder seguir viendo el progreso aquí en directo.", false);
            logStack.Children.Add(_cbTee);

            right.Children.Add(UiHelpers.CreateCard("Archivo de registro (/LOG, /UNILOG, /TEE)", "Redirigir con /LOG mejora el rendimiento en copias multihilo masivas.", logStack, false));

            // Job Options Card
            var jobStack = new StackPanel();
            var jobGrid = new Grid();
            jobGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(190) });
            jobGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            _tbJob = CreateTextBox("Nombre o ruta de archivo .RCJ (sin o con extensión)");
            _tbSaveJob = CreateTextBox("Nombre o ruta para guardar archivo .RCJ");
            _tbExtraArgs = CreateTextBox("Opcional: cualquier parámetro adicional de Robocopy");

            AddFormRow(jobGrid, 0, "/JOB:trabajo — Cargar RCJ:", _tbJob, "Toma parámetros del archivo de trabajo (.RCJ) nombrado.");
            AddFormRow(jobGrid, 1, "/SAVE:trabajo — Guardar RCJ:", _tbSaveJob, "Guarda los parámetros actuales en un archivo de trabajo (.RCJ) de Robocopy.");
            AddFormRow(jobGrid, 2, "Argumentos extra manuales:", _tbExtraArgs, "Permite añadir parámetros personalizados adicionales al final del comando.");
            jobStack.Children.Add(jobGrid);

            var jobChecks = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            _cbQuit = CreateOptionCheck("/QUIT — Salir tras procesar comando", "Sale inmediatamente después de analizar los parámetros (útil con /SAVE o para verificar).", false);
            _cbNoSD = CreateOptionCheck("/NOSD — Sin directorio de origen", "No especifica directorio de origen (útil al crear plantillas .RCJ).", false);
            _cbNoDD = CreateOptionCheck("/NODD — Sin directorio de destino", "No especifica directorio de destino (útil al crear plantillas .RCJ).", false);
            _cbIF = CreateOptionCheck("/IF — Incluir archivos siguientes", "Marca los patrones de archivo posteriores como archivos a incluir (usado en archivos .RCJ).", false);
            jobChecks.Children.Add(_cbQuit); jobChecks.Children.Add(_cbNoSD); jobChecks.Children.Add(_cbNoDD); jobChecks.Children.Add(_cbIF);
            jobStack.Children.Add(jobChecks);

            right.Children.Add(UiHelpers.CreateCard("Opciones de trabajo (.RCJ) y parámetros extra", null, jobStack, false));

            Grid.SetColumn(left, 0);
            Grid.SetColumn(right, 1);
            twoCol.Children.Add(left);
            twoCol.Children.Add(right);
            mainPanel.Children.Add(twoCol);

            scroll.Content = mainPanel;
            return scroll;
        }

        // =========================================================================
        // BOTTOM DOCK: LIVE COMMAND PREVIEW + ACTION BUTTONS
        // =========================================================================
        private UIElement BuildBottomControlDock()
        {
            var stack = new StackPanel();

            // Live command preview row
            var cmdDock = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            var lblCmd = new TextBlock
            {
                Text = "Comando:",
                FontWeight = FontWeights.SemiBold,
                FontSize = 12,
                Foreground = UiHelpers.TextSecondary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 8, 0)
            };
            DockPanel.SetDock(lblCmd, Dock.Left);
            cmdDock.Children.Add(lblCmd);

            _btnCopyCmd = UiHelpers.CreateStyledButton("📋 Copiar", Brushes.White, UiHelpers.TextPrimary, _btnStyle, "Copiar comando completo al portapapeles", 90);
            _btnCopyCmd.Padding = new Thickness(8, 4, 8, 4);
            _btnCopyCmd.FontSize = 12;
            _btnCopyCmd.Margin = new Thickness(6, 0, 0, 0);
            _btnCopyCmd.Click += OnCopyCommandClick;
            DockPanel.SetDock(_btnCopyCmd, Dock.Right);
            cmdDock.Children.Add(_btnCopyCmd);

            _txtCommandPreview = new TextBox
            {
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 11.5,
                Background = UiHelpers.BgCardAlt,
                Foreground = UiHelpers.TextPrimary,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(8, 5, 8, 5),
                VerticalContentAlignment = VerticalAlignment.Center
            };
            cmdDock.Children.Add(_txtCommandPreview);
            stack.Children.Add(cmdDock);

            // Action Controls Bar
            var actionDock = new DockPanel();

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal };
            _btnStart = UiHelpers.CreateStyledButton("▶ Iniciar Copia", UiHelpers.AccentBlue, Brushes.White, _btnStyle, "Ejecutar Robocopy con la configuración actual.", 142);
            _btnStart.Margin = new Thickness(0, 0, 8, 0);
            _btnStart.Click += delegate { StartOperation(false); };

            _btnSimulate = UiHelpers.CreateStyledButton("🔍 Simular (/L)", UiHelpers.AccentTeal, Brushes.White, _btnStyle, "Prueba 100% segura: muestra exactamente qué archivos se copiarían o borrarían sin modificar nada.", 135);
            _btnSimulate.Margin = new Thickness(0, 0, 14, 0);
            _btnSimulate.Click += delegate { StartOperation(true); };

            _btnPause = UiHelpers.CreateStyledButton("⏸ Pausar", UiHelpers.AccentAmber, Brushes.White, _btnStyle, "Pausa temporalmente todos los hilos de Robocopy.", 105);
            _btnPause.Margin = new Thickness(0, 0, 8, 0);
            _btnPause.Click += delegate { _runner.Pause(); };

            _btnResume = UiHelpers.CreateStyledButton("▶ Reanudar", UiHelpers.AccentGreen, Brushes.White, _btnStyle, "Reanuda el proceso pausado exactamente donde estaba.", 112);
            _btnResume.Margin = new Thickness(0, 0, 8, 0);
            _btnResume.Click += delegate { _runner.Resume(); };

            _btnStop = UiHelpers.CreateStyledButton("⏹ Interrumpir", UiHelpers.AccentRed, Brushes.White, _btnStyle, "Detiene Robocopy de forma segura. Podrás volver a iniciarlo más tarde y omitirá lo ya copiado.", 122);
            _btnStop.Click += OnStopClick;

            btnRow.Children.Add(_btnStart);
            btnRow.Children.Add(_btnSimulate);
            btnRow.Children.Add(_btnPause);
            btnRow.Children.Add(_btnResume);
            btnRow.Children.Add(_btnStop);
            DockPanel.SetDock(btnRow, Dock.Left);
            actionDock.Children.Add(btnRow);

            // Right mini status indicator
            var miniStatus = new StackPanel { Orientation = Orientation.Vertical, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, MinWidth = 175 };
            _lblBottomStatus = new TextBlock { Text = "Listo para copiar", FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = UiHelpers.TextSecondary, HorizontalAlignment = HorizontalAlignment.Right };
            _miniProgressBar = new ProgressBar { Height = 6, Width = 170, Minimum = 0, Maximum = 100, Value = 0, Margin = new Thickness(0, 4, 0, 0), Foreground = UiHelpers.AccentBlue, Background = UiHelpers.BorderSubtle, BorderThickness = new Thickness(0) };
            miniStatus.Children.Add(_lblBottomStatus);
            miniStatus.Children.Add(_miniProgressBar);
            DockPanel.SetDock(miniStatus, Dock.Right);
            actionDock.Children.Add(miniStatus);

            stack.Children.Add(actionDock);

            return new Border
            {
                Background = UiHelpers.BgCard,
                BorderBrush = UiHelpers.BorderSubtle,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12, 10, 12, 10),
                Child = stack
            };
        }

        // =========================================================================
        // UI HELPER BUILDERS
        // =========================================================================
        private Grid CreateTwoColumnGrid()
        {
            var g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            return g;
        }

        private TextBox CreateTextBox(string tooltip)
        {
            var tb = new TextBox
            {
                Style = _txtStyle,
                ToolTip = string.IsNullOrEmpty(tooltip) ? null : UiHelpers.CreateTooltip(tooltip)
            };
            tb.TextChanged += OnOptionChanged;
            return tb;
        }

        private CheckBox CreateOptionCheck(string label, string tooltip, bool isDanger)
        {
            var cb = UiHelpers.CreateOptionCheckBox(label, tooltip, _chkStyle, isDanger);
            cb.Checked += OnOptionChanged;
            cb.Unchecked += OnOptionChanged;
            return cb;
        }

        private void AddFormRow(Grid grid, int rowIndex, string label, TextBox tb, string tooltip)
        {
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            var lbl = new TextBlock
            {
                Text = label,
                FontSize = 12,
                Foreground = UiHelpers.TextPrimary,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 4, 8, 4),
                ToolTip = UiHelpers.CreateTooltip(tooltip)
            };
            tb.Margin = new Thickness(0, 3, 0, 3);
            Grid.SetRow(lbl, rowIndex); Grid.SetColumn(lbl, 0);
            Grid.SetRow(tb, rowIndex); Grid.SetColumn(tb, 1);
            grid.Children.Add(lbl);
            grid.Children.Add(tb);
        }

        private UIElement BuildAttributePicker(string label, TextBox targetBox, string allowedLetters)
        {
            var panel = new StackPanel { Margin = new Thickness(0, 6, 0, 2) };
            var topRow = new DockPanel();
            var lbl = new TextBlock { Text = label, FontSize = 12, FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Width = 148 };
            DockPanel.SetDock(lbl, Dock.Left);
            topRow.Children.Add(lbl);
            topRow.Children.Add(targetBox);
            panel.Children.Add(topRow);

            var chips = new WrapPanel { Margin = new Thickness(148, 4, 0, 0) };
            var descriptions = new Dictionary<char, string>
            {
                { 'R', "R = Solo lectura (Read-only)" },
                { 'A', "A = Archivo (Archive)" },
                { 'S', "S = Sistema (System)" },
                { 'H', "H = Oculto (Hidden)" },
                { 'C', "C = Comprimido (Compressed)" },
                { 'N', "N = No indexado (Not content indexed)" },
                { 'E', "E = Cifrado (Encrypted)" },
                { 'T', "T = Temporal (Temporary)" },
                { 'O', "O = Sin conexión (Offline)" }
            };

            foreach (char ch in allowedLetters)
            {
                char letter = ch;
                var chipBtn = new Button
                {
                    Content = letter.ToString(),
                    Style = _btnStyle,
                    Padding = new Thickness(6, 1, 6, 1),
                    FontSize = 11,
                    Margin = new Thickness(0, 0, 3, 2),
                    Background = UiHelpers.BgCardAlt,
                    ToolTip = UiHelpers.CreateTooltip("Pulsa para alternar: " + (descriptions.ContainsKey(letter) ? descriptions[letter] : letter.ToString()))
                };
                chipBtn.Click += delegate
                {
                    string cur = (targetBox.Text ?? "").ToUpperInvariant();
                    if (cur.IndexOf(letter) >= 0)
                        targetBox.Text = cur.Replace(letter.ToString(), "");
                    else
                        targetBox.Text = cur + letter;
                };
                chips.Children.Add(chipBtn);
            }
            panel.Children.Add(chips);
            return panel;
        }

        private void EnableFolderDragDrop(TextBox tb)
        {
            tb.PreviewDragOver += delegate(object sender, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    e.Effects = DragDropEffects.Copy;
                    e.Handled = true;
                }
            };
            tb.Drop += delegate(object sender, DragEventArgs e)
            {
                if (e.Data.GetDataPresent(DataFormats.FileDrop))
                {
                    string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                    if (files != null && files.Length > 0)
                    {
                        string path = files[0];
                        if (File.Exists(path)) path = Path.GetDirectoryName(path);
                        tb.Text = path;
                    }
                }
            };
        }

        // =========================================================================
        // SYNC UI <-> OPTIONS
        // =========================================================================
        private void OnOptionChanged(object sender, EventArgs e)
        {
            if (_isSyncingUi) return;
            ReadUiIntoOptions();
            UpdateCommandPreview();
        }

        private void ReadUiIntoOptions()
        {
            _options.Source = _txtSource.Text;
            _options.Destination = _txtDest.Text;
            _options.FilePatterns = _txtPatterns.Text;

            // Tab 1
            _options.SubdirsNonEmpty = _cbS.IsChecked == true;
            _options.SubdirsEmpty = _cbE.IsChecked == true;
            _options.UseLevels = _cbLev.IsChecked == true;
            _options.Levels = _tbLev.Text;
            _options.RestartableMode = _cbZ.IsChecked == true;
            _options.BackupMode = _cbB.IsChecked == true;
            _options.RestartableOrBackup = _cbZB.IsChecked == true;
            _options.UnbufferedIO = _cbJ.IsChecked == true;
            _options.EfsRaw = _cbEfsRaw.IsChecked == true;

            _options.UseCustomCopyFlags = _cbUseCopy.IsChecked == true;
            _options.CopyD = _cbCopyD.IsChecked == true;
            _options.CopyA = _cbCopyA.IsChecked == true;
            _options.CopyT = _cbCopyT.IsChecked == true;
            _options.CopyS = _cbCopyS.IsChecked == true;
            _options.CopyO = _cbCopyO.IsChecked == true;
            _options.CopyU = _cbCopyU.IsChecked == true;
            _options.CopyX = _cbCopyX.IsChecked == true;

            _options.CopySec = _cbSec.IsChecked == true;
            _options.CopyAll = _cbCopyAll.IsChecked == true;
            _options.NoCopy = _cbNoCopy.IsChecked == true;
            _options.SecFix = _cbSecFix.IsChecked == true;
            _options.TimFix = _cbTimFix.IsChecked == true;

            _options.UseCustomDCopyFlags = _cbUseDCopy.IsChecked == true;
            _options.DCopyD = _cbDCopyD.IsChecked == true;
            _options.DCopyA = _cbDCopyA.IsChecked == true;
            _options.DCopyT = _cbDCopyT.IsChecked == true;
            _options.DCopyE = _cbDCopyE.IsChecked == true;
            _options.DCopyX = _cbDCopyX.IsChecked == true;
            _options.NoDCopy = _cbNoDCopy.IsChecked == true;

            _options.Purge = _cbPurge.IsChecked == true;
            _options.Mirror = _cbMir.IsChecked == true;
            _options.MoveFiles = _cbMov.IsChecked == true;
            _options.MoveFilesAndDirs = _cbMove.IsChecked == true;

            _options.AddAttributes = _tbAddAttr.Text;
            _options.RemoveAttributes = _tbRemAttr.Text;

            _options.CreateTreeZeroLen = _cbCreate.IsChecked == true;
            _options.FatNames = _cbFat.IsChecked == true;
            _options.DisableLongPaths = _cb256.IsChecked == true;
            _options.CopyJunctions = _cbSJ.IsChecked == true;
            _options.CopySymlinks = _cbSL.IsChecked == true;

            _options.UseMultithread = _cbMT.IsChecked == true;
            _options.ThreadCount = _tbMT.Text;
            _options.NoOffload = _cbNoOffload.IsChecked == true;
            _options.Compress = _cbCompress.IsChecked == true;
            var sparseItem = _cmbSparse.SelectedItem as ComboBoxItem;
            _options.SparseMode = sparseItem != null ? (string)sparseItem.Tag : "";
            _options.NoClone = _cbNoClone.IsChecked == true;

            // Tab 2
            _options.OnlyArchiveAttr = _cbA.IsChecked == true;
            _options.OnlyArchiveReset = _cbM.IsChecked == true;
            _options.IncludeAttributes = _tbIA.Text;
            _options.ExcludeAttributes = _tbXA.Text;
            _options.ExcludeFiles = _tbXF.Text;
            _options.ExcludeDirs = _tbXD.Text;

            _options.ExcludeChanged = _cbXC.IsChecked == true;
            _options.ExcludeNewer = _cbXN.IsChecked == true;
            _options.ExcludeOlder = _cbXO.IsChecked == true;
            _options.ExcludeExtra = _cbXX.IsChecked == true;
            _options.ExcludeLonely = _cbXL.IsChecked == true;
            _options.IncludeSame = _cbIS.IsChecked == true;
            _options.IncludeTweaked = _cbIT.IsChecked == true;
            _options.IncludeModified = _cbIM.IsChecked == true;

            _options.MaxSize = _tbMax.Text;
            _options.MinSize = _tbMin.Text;
            _options.MaxAge = _tbMaxAge.Text;
            _options.MinAge = _tbMinAge.Text;
            _options.MaxLastAccess = _tbMaxLad.Text;
            _options.MinLastAccess = _tbMinLad.Text;

            _options.FatFileTimes = _cbFFT.IsChecked == true;
            _options.CompensateDst = _cbDST.IsChecked == true;
            _options.ExcludeAllJunctions = _cbXJ.IsChecked == true;
            _options.ExcludeDirJunctions = _cbXJD.IsChecked == true;
            _options.ExcludeFileSymlinks = _cbXJF.IsChecked == true;

            // Tab 3
            _options.UseRetries = _cbR.IsChecked == true;
            _options.Retries = _tbR.Text;
            _options.UseWait = _cbW.IsChecked == true;
            _options.WaitSeconds = _tbW.Text;
            _options.SaveRetriesToReg = _cbReg.IsChecked == true;
            _options.WaitForShareNames = _cbTbd.IsChecked == true;

            _options.LowFreeSpaceMode = _cbLfsm.IsChecked == true;
            _options.LowFreeSpaceFloor = _tbLfsmFloor.Text;
            _options.InterPacketGap = _tbIpg.Text;
            _options.IoMaxSize = _tbIoMaxSize.Text;
            _options.IoRate = _tbIoRate.Text;
            _options.IoThreshold = _tbThreshold.Text;

            _options.MonitorChanges = _tbMon.Text;
            _options.MonitorMinutes = _tbMot.Text;
            _options.RunHours = _tbRH.Text;
            _options.CheckRunHoursPerFile = _cbPF.IsChecked == true;

            // Tab 4
            _options.ListOnly = _cbL.IsChecked == true;
            _options.ReportExtra = _cbX.IsChecked == true;
            _options.Verbose = _cbV.IsChecked == true;
            _options.IncludeTimestamps = _cbTS.IsChecked == true;
            _options.IncludeFullPath = _cbFP.IsChecked == true;
            _options.SizesInBytes = _cbBytes.IsChecked == true;
            _options.NoSizes = _cbNS.IsChecked == true;
            _options.NoClasses = _cbNC.IsChecked == true;
            _options.NoFileList = _cbNFL.IsChecked == true;
            _options.NoDirList = _cbNDL.IsChecked == true;
            _options.NoProgress = _cbNP.IsChecked == true;
            _options.ShowEta = _cbEta.IsChecked == true;
            _options.NoJobHeader = _cbNJH.IsChecked == true;
            _options.NoJobSummary = _cbNJS.IsChecked == true;
            _options.OutputUnicode = _cbUnicode.IsChecked == true;

            var logItem = _cmbLogMode.SelectedItem as ComboBoxItem;
            _options.LogMode = logItem != null ? (string)logItem.Tag : "";
            _options.LogFilePath = _tbLogFile.Text;
            _options.TeeOutput = _cbTee.IsChecked == true;

            _options.LoadJobName = _tbJob.Text;
            _options.SaveJobName = _tbSaveJob.Text;
            _options.QuitAfterParse = _cbQuit.IsChecked == true;
            _options.NoSourceDir = _cbNoSD.IsChecked == true;
            _options.NoDestDir = _cbNoDD.IsChecked == true;
            _options.IncludeFollowingFiles = _cbIF.IsChecked == true;
            _options.ExtraRawArgs = _tbExtraArgs.Text;
        }

        private void SyncOptionsToUi()
        {
            _isSyncingUi = true;
            try
            {
                _txtSource.Text = _options.Source ?? "";
                _txtDest.Text = _options.Destination ?? "";
                _txtPatterns.Text = _options.FilePatterns ?? "*.*";

                _cbS.IsChecked = _options.SubdirsNonEmpty;
                _cbE.IsChecked = _options.SubdirsEmpty;
                _cbLev.IsChecked = _options.UseLevels;
                _tbLev.Text = _options.Levels ?? "";
                _cbZ.IsChecked = _options.RestartableMode;
                _cbB.IsChecked = _options.BackupMode;
                _cbZB.IsChecked = _options.RestartableOrBackup;
                _cbJ.IsChecked = _options.UnbufferedIO;
                _cbEfsRaw.IsChecked = _options.EfsRaw;

                _cbUseCopy.IsChecked = _options.UseCustomCopyFlags;
                _cbCopyD.IsChecked = _options.CopyD;
                _cbCopyA.IsChecked = _options.CopyA;
                _cbCopyT.IsChecked = _options.CopyT;
                _cbCopyS.IsChecked = _options.CopyS;
                _cbCopyO.IsChecked = _options.CopyO;
                _cbCopyU.IsChecked = _options.CopyU;
                _cbCopyX.IsChecked = _options.CopyX;

                _cbSec.IsChecked = _options.CopySec;
                _cbCopyAll.IsChecked = _options.CopyAll;
                _cbNoCopy.IsChecked = _options.NoCopy;
                _cbSecFix.IsChecked = _options.SecFix;
                _cbTimFix.IsChecked = _options.TimFix;

                _cbUseDCopy.IsChecked = _options.UseCustomDCopyFlags;
                _cbDCopyD.IsChecked = _options.DCopyD;
                _cbDCopyA.IsChecked = _options.DCopyA;
                _cbDCopyT.IsChecked = _options.DCopyT;
                _cbDCopyE.IsChecked = _options.DCopyE;
                _cbDCopyX.IsChecked = _options.DCopyX;
                _cbNoDCopy.IsChecked = _options.NoDCopy;

                _cbPurge.IsChecked = _options.Purge;
                _cbMir.IsChecked = _options.Mirror;
                _cbMov.IsChecked = _options.MoveFiles;
                _cbMove.IsChecked = _options.MoveFilesAndDirs;

                _tbAddAttr.Text = _options.AddAttributes ?? "";
                _tbRemAttr.Text = _options.RemoveAttributes ?? "";

                _cbCreate.IsChecked = _options.CreateTreeZeroLen;
                _cbFat.IsChecked = _options.FatNames;
                _cb256.IsChecked = _options.DisableLongPaths;
                _cbSJ.IsChecked = _options.CopyJunctions;
                _cbSL.IsChecked = _options.CopySymlinks;

                _cbMT.IsChecked = _options.UseMultithread;
                _tbMT.Text = _options.ThreadCount ?? "8";
                _cbNoOffload.IsChecked = _options.NoOffload;
                _cbCompress.IsChecked = _options.Compress;
                SelectComboByTag(_cmbSparse, _options.SparseMode ?? "");
                _cbNoClone.IsChecked = _options.NoClone;

                _cbA.IsChecked = _options.OnlyArchiveAttr;
                _cbM.IsChecked = _options.OnlyArchiveReset;
                _tbIA.Text = _options.IncludeAttributes ?? "";
                _tbXA.Text = _options.ExcludeAttributes ?? "";
                _tbXF.Text = _options.ExcludeFiles ?? "";
                _tbXD.Text = _options.ExcludeDirs ?? "";

                _cbXC.IsChecked = _options.ExcludeChanged;
                _cbXN.IsChecked = _options.ExcludeNewer;
                _cbXO.IsChecked = _options.ExcludeOlder;
                _cbXX.IsChecked = _options.ExcludeExtra;
                _cbXL.IsChecked = _options.ExcludeLonely;
                _cbIS.IsChecked = _options.IncludeSame;
                _cbIT.IsChecked = _options.IncludeTweaked;
                _cbIM.IsChecked = _options.IncludeModified;

                _tbMax.Text = _options.MaxSize ?? "";
                _tbMin.Text = _options.MinSize ?? "";
                _tbMaxAge.Text = _options.MaxAge ?? "";
                _tbMinAge.Text = _options.MinAge ?? "";
                _tbMaxLad.Text = _options.MaxLastAccess ?? "";
                _tbMinLad.Text = _options.MinLastAccess ?? "";

                _cbFFT.IsChecked = _options.FatFileTimes;
                _cbDST.IsChecked = _options.CompensateDst;
                _cbXJ.IsChecked = _options.ExcludeAllJunctions;
                _cbXJD.IsChecked = _options.ExcludeDirJunctions;
                _cbXJF.IsChecked = _options.ExcludeFileSymlinks;

                _cbR.IsChecked = _options.UseRetries;
                _tbR.Text = _options.Retries ?? "3";
                _cbW.IsChecked = _options.UseWait;
                _tbW.Text = _options.WaitSeconds ?? "5";
                _cbReg.IsChecked = _options.SaveRetriesToReg;
                _cbTbd.IsChecked = _options.WaitForShareNames;

                _cbLfsm.IsChecked = _options.LowFreeSpaceMode;
                _tbLfsmFloor.Text = _options.LowFreeSpaceFloor ?? "";
                _tbIpg.Text = _options.InterPacketGap ?? "";
                _tbIoMaxSize.Text = _options.IoMaxSize ?? "";
                _tbIoRate.Text = _options.IoRate ?? "";
                _tbThreshold.Text = _options.IoThreshold ?? "";

                _tbMon.Text = _options.MonitorChanges ?? "";
                _tbMot.Text = _options.MonitorMinutes ?? "";
                _tbRH.Text = _options.RunHours ?? "";
                _cbPF.IsChecked = _options.CheckRunHoursPerFile;

                _cbL.IsChecked = _options.ListOnly;
                _cbX.IsChecked = _options.ReportExtra;
                _cbV.IsChecked = _options.Verbose;
                _cbTS.IsChecked = _options.IncludeTimestamps;
                _cbFP.IsChecked = _options.IncludeFullPath;
                _cbBytes.IsChecked = _options.SizesInBytes;
                _cbNS.IsChecked = _options.NoSizes;
                _cbNC.IsChecked = _options.NoClasses;
                _cbNFL.IsChecked = _options.NoFileList;
                _cbNDL.IsChecked = _options.NoDirList;
                _cbNP.IsChecked = _options.NoProgress;
                _cbEta.IsChecked = _options.ShowEta;
                _cbNJH.IsChecked = _options.NoJobHeader;
                _cbNJS.IsChecked = _options.NoJobSummary;
                _cbUnicode.IsChecked = _options.OutputUnicode;

                SelectComboByTag(_cmbLogMode, _options.LogMode ?? "");
                _tbLogFile.Text = _options.LogFilePath ?? "";
                _cbTee.IsChecked = _options.TeeOutput;

                _tbJob.Text = _options.LoadJobName ?? "";
                _tbSaveJob.Text = _options.SaveJobName ?? "";
                _cbQuit.IsChecked = _options.QuitAfterParse;
                _cbNoSD.IsChecked = _options.NoSourceDir;
                _cbNoDD.IsChecked = _options.NoDestDir;
                _cbIF.IsChecked = _options.IncludeFollowingFiles;
                _tbExtraArgs.Text = _options.ExtraRawArgs ?? "";
            }
            finally
            {
                _isSyncingUi = false;
            }
        }

        private static void SelectComboByTag(ComboBox combo, string tag)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var item = combo.Items[i] as ComboBoxItem;
                if (item != null && string.Equals((string)item.Tag, tag, StringComparison.OrdinalIgnoreCase))
                {
                    combo.SelectedIndex = i;
                    return;
                }
            }
            if (combo.Items.Count > 0) combo.SelectedIndex = 0;
        }

        private void UpdateCommandPreview()
        {
            _txtCommandPreview.Text = _options.BuildDisplayCommand(false);

            // Live safety & incompatibility banner
            var val = _options.Validate(false);
            var messages = new List<string>();

            // Show incompatibilities or destructive notices in banner (ignore empty source/dest until user clicks Run)
            foreach (var err in val.Errors)
            {
                if (err.StartsWith("Debes especificar") || err.StartsWith("La carpeta de Origen no existe")) continue;
                messages.Add("❌ " + err);
            }
            foreach (var d in val.DestructiveNotes)
                messages.Add("⚠️ " + d.TrimStart('•', ' '));
            foreach (var w in val.Warnings)
                messages.Add("ℹ️ " + w);

            if (messages.Count > 0)
            {
                bool isDanger = val.IsDestructive || messages.Exists(delegate(string m) { return m.StartsWith("❌"); });
                _bannerBorder.Background = isDanger ? UiHelpers.BgDangerCard : UiHelpers.BgWarningBanner;
                _bannerBorder.BorderBrush = isDanger ? UiHelpers.BorderDanger : UiHelpers.BorderWarning;
                _bannerText.Foreground = isDanger ? UiHelpers.TextDanger : UiHelpers.TextWarning;
                _bannerText.Text = string.Join("\n", messages.ToArray());
                _bannerBorder.Visibility = Visibility.Visible;

                // Visual safety cue on Start button
                if (val.IsDestructive)
                {
                    _btnStart.Background = UiHelpers.AccentRed;
                    _btnStart.BorderBrush = UiHelpers.AccentRed;
                    _btnStart.Content = "⚠️ Iniciar (Destructivo)";
                }
                else
                {
                    _btnStart.Background = UiHelpers.AccentBlue;
                    _btnStart.BorderBrush = UiHelpers.AccentBlue;
                    _btnStart.Content = "▶ Iniciar Copia";
                }
            }
            else
            {
                _bannerBorder.Visibility = Visibility.Collapsed;
                _btnStart.Background = UiHelpers.AccentBlue;
                _btnStart.BorderBrush = UiHelpers.AccentBlue;
                _btnStart.Content = "▶ Iniciar Copia";
            }
        }

        // =========================================================================
        // EXECUTION & PROCESS CONTROLS
        // =========================================================================
        private void StartOperation(bool forceSimulation)
        {
            ReadUiIntoOptions();
            var val = _options.Validate(forceSimulation);

            if (!val.IsValid)
            {
                MessageBox.Show(
                    "Corrige los siguientes problemas antes de continuar:\n\n• " + string.Join("\n• ", val.Errors.ToArray()),
                    "Validación de seguridad",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return;
            }

            if (!forceSimulation && val.IsDestructive)
            {
                var dlg = new DestructiveConfirmDialog(
                    this,
                    _options.Source,
                    _options.Destination,
                    val.DestructiveNotes,
                    _options.BuildDisplayCommand(false),
                    _btnStyle);
                dlg.ShowDialog();

                if (dlg.UserChoice == "cancel") return;
                if (dlg.UserChoice == "simulate") forceSimulation = true;
            }

            // Switch to Console tab so the user immediately sees progress
            _mainTabs.SelectedItem = _tabConsole;
            _progressBar.IsIndeterminate = true;
            _miniProgressBar.IsIndeterminate = true;
            _lblPercent.Text = "...";
            _lblCurrentFile.Text = forceSimulation ? "Analizando archivos (modo simulación /L)..." : "Iniciando transferencia...";
            _lblFilesValue.Text = "0";
            _lblErrorsValue.Text = "0";
            _lblErrorsValue.Foreground = UiHelpers.TextSecondary;
            _lblElapsedValue.Text = "00:00:00";

            string args = _options.BuildArguments(forceSimulation);
            bool started = _runner.Start(args, _options.OutputUnicode, forceSimulation);
            if (!started)
            {
                MessageBox.Show("Ya hay una operación de Robocopy en curso.", "Robocopy GUI", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnStopClick(object sender, RoutedEventArgs e)
        {
            var res = MessageBox.Show(
                "¿Seguro que deseas interrumpir la operación actual de Robocopy?\n\n" +
                "Los archivos ya copiados se conservarán. Si vuelves a iniciar más tarde, Robocopy omitirá los archivos ya completados.",
                "Interrumpir operación",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (res == MessageBoxResult.Yes)
            {
                _runner.Stop();
            }
        }

        private void OnRunnerStateChanged(RunnerState state)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                UpdateRunnerButtons(state);
            }));
        }

        private void UpdateRunnerButtons(RunnerState state)
        {
            bool idle = (state == RunnerState.Idle);
            bool running = (state == RunnerState.Running);
            bool paused = (state == RunnerState.Paused);

            _btnStart.IsEnabled = idle;
            _btnSimulate.IsEnabled = idle;
            _btnPause.IsEnabled = running;
            _btnResume.IsEnabled = paused;
            _btnStop.IsEnabled = (running || paused);

            foreach (var elem in _editableSections)
            {
                elem.IsEnabled = idle;
            }

            switch (state)
            {
                case RunnerState.Idle:
                    _progressBar.IsIndeterminate = false;
                    _miniProgressBar.IsIndeterminate = false;
                    break;
                case RunnerState.Running:
                    _lblStatusValue.Text = "En ejecución";
                    _lblStatusValue.Foreground = UiHelpers.AccentBlue;
                    _lblBottomStatus.Text = "Copiando...";
                    _lblBottomStatus.Foreground = UiHelpers.AccentBlue;
                    break;
                case RunnerState.Paused:
                    _lblStatusValue.Text = "En pausa";
                    _lblStatusValue.Foreground = UiHelpers.AccentAmber;
                    _lblBottomStatus.Text = "⏸ Pausado";
                    _lblBottomStatus.Foreground = UiHelpers.AccentAmber;
                    _progressBar.IsIndeterminate = false;
                    _miniProgressBar.IsIndeterminate = false;
                    break;
                case RunnerState.Stopping:
                    _lblStatusValue.Text = "Deteniendo...";
                    _lblStatusValue.Foreground = UiHelpers.AccentRed;
                    _lblBottomStatus.Text = "Deteniendo...";
                    _lblBottomStatus.Foreground = UiHelpers.AccentRed;
                    break;
            }
        }

        private void OnRunnerOutput(string line, LogLevel level)
        {
            lock (_logQueueLock)
            {
                _logQueue.Enqueue(new KeyValuePair<string, LogLevel>(line, level));
            }
        }

        private void OnRunnerFileProgress(double pct)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _progressBar.IsIndeterminate = false;
                _miniProgressBar.IsIndeterminate = false;
                _progressBar.Value = pct;
                _miniProgressBar.Value = pct;
                _lblPercent.Text = string.Format("{0:0.0}%", pct);
            }));
        }

        private void OnRunnerCurrentFile(string file)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                _lblCurrentFile.Text = file;
            }));
        }

        private void OnRunnerCompleted(RobocopyCompletedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(delegate
            {
                FlushLogQueue();
                _progressBar.IsIndeterminate = false;
                _miniProgressBar.IsIndeterminate = false;

                if (e.WasInterrupted)
                {
                    _lblStatusValue.Text = "Interrumpido";
                    _lblStatusValue.Foreground = UiHelpers.AccentAmber;
                    _lblBottomStatus.Text = "⏹ Interrumpido";
                    _lblBottomStatus.Foreground = UiHelpers.AccentAmber;
                }
                else if (e.IsSuccess)
                {
                    _progressBar.Value = 100;
                    _miniProgressBar.Value = 100;
                    _lblPercent.Text = "100%";
                    _lblStatusValue.Text = e.WasSimulation ? "Simulación OK" : "Completado";
                    _lblStatusValue.Foreground = UiHelpers.AccentGreen;
                    _lblBottomStatus.Text = e.WasSimulation ? "✅ Simulación OK" : "✅ Completado";
                    _lblBottomStatus.Foreground = UiHelpers.AccentGreen;
                }
                else
                {
                    _lblStatusValue.Text = "Con errores (" + e.ExitCode + ")";
                    _lblStatusValue.Foreground = UiHelpers.AccentRed;
                    _lblBottomStatus.Text = "❌ Error (" + e.ExitCode + ")";
                    _lblBottomStatus.Foreground = UiHelpers.AccentRed;
                }

                _lblCurrentFile.Text = e.SummaryTitle;
                _lblElapsedValue.Text = FormatTimeSpan(e.Elapsed);
                _lblFilesValue.Text = e.FilesDetected.ToString("N0");
                _lblErrorsValue.Text = e.ErrorsDetected.ToString("N0");
                _lblErrorsValue.Foreground = e.ErrorsDetected > 0 ? UiHelpers.AccentRed : UiHelpers.AccentGreen;

                AppendConsoleLine("──────────────────────────────────────────────────────────────────────", LogLevel.Muted);
                AppendConsoleLine(e.SummaryTitle + " — Tiempo: " + FormatTimeSpan(e.Elapsed), e.IsSuccess ? LogLevel.Success : (e.WasInterrupted ? LogLevel.Warning : LogLevel.Error));
                AppendConsoleLine(e.SummaryDetails, e.IsSuccess ? LogLevel.Info : LogLevel.Warning);
                AppendConsoleLine("──────────────────────────────────────────────────────────────────────", LogLevel.Muted);
            }));
        }

        private void OnUiTimerTick(object sender, EventArgs e)
        {
            FlushLogQueue();
            var state = _runner.State;
            if (state == RunnerState.Running || state == RunnerState.Paused)
            {
                _lblElapsedValue.Text = FormatTimeSpan(_runner.Elapsed);
                _lblFilesValue.Text = _runner.FilesDetected.ToString("N0");
                int errs = _runner.ErrorsDetected;
                _lblErrorsValue.Text = errs.ToString("N0");
                _lblErrorsValue.Foreground = errs > 0 ? UiHelpers.AccentRed : UiHelpers.TextSecondary;
            }
        }

        private void FlushLogQueue()
        {
            List<KeyValuePair<string, LogLevel>> batch = null;
            lock (_logQueueLock)
            {
                if (_logQueue.Count == 0) return;
                int take = Math.Min(_logQueue.Count, 200);
                batch = new List<KeyValuePair<string, LogLevel>>(take);
                for (int i = 0; i < take; i++)
                    batch.Add(_logQueue.Dequeue());
            }

            foreach (var item in batch)
            {
                AppendConsoleLine(item.Key, item.Value);
            }

            if (_chkAutoScroll.IsChecked == true)
            {
                _consoleBox.ScrollToEnd();
            }
        }

        private void AppendConsoleLine(string text, LogLevel level)
        {
            _plainLogBuffer.AppendLine(text);

            SolidColorBrush brush;
            switch (level)
            {
                case LogLevel.Error: brush = UiHelpers.BrushFromHex("#F87171"); break;
                case LogLevel.Warning: brush = UiHelpers.BrushFromHex("#FBBF24"); break;
                case LogLevel.Success: brush = UiHelpers.BrushFromHex("#4ADE80"); break;
                case LogLevel.Info: brush = UiHelpers.BrushFromHex("#60A5FA"); break;
                case LogLevel.Muted: brush = UiHelpers.BrushFromHex("#94A3B8"); break;
                default: brush = UiHelpers.BrushFromHex("#E2E8F0"); break;
            }

            var para = new Paragraph(new Run(text) { Foreground = brush })
            {
                Margin = new Thickness(0, 0, 0, 1)
            };
            _consoleBox.Document.Blocks.Add(para);

            while (_consoleBox.Document.Blocks.Count > MaxConsoleParagraphs)
            {
                _consoleBox.Document.Blocks.Remove(_consoleBox.Document.Blocks.FirstBlock);
            }
        }

        private void ClearConsole()
        {
            _consoleBox.Document.Blocks.Clear();
            _plainLogBuffer.Clear();
        }

        // =========================================================================
        // DIALOGS & UTILITY ACTIONS
        // =========================================================================
        private void PickFolderInto(TextBox target, string title)
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            string selected = NativeMethods.PickFolder(hwnd, title, target.Text);
            if (!string.IsNullOrEmpty(selected))
            {
                target.Text = selected;
            }
        }

        private void OpenFolderInExplorer(string path)
        {
            string clean = (path ?? "").Trim().Trim('"');
            if (!string.IsNullOrEmpty(clean) && Directory.Exists(clean))
            {
                try { Process.Start("explorer.exe", "\"" + clean + "\""); } catch { }
            }
            else
            {
                MessageBox.Show("La carpeta aún no existe o la ruta está vacía.", "Abrir carpeta", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void OnBrowseLogFileClick(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Seleccionar archivo de registro (Log)",
                Filter = "Archivo de registro (*.log)|*.log|Archivo de texto (*.txt)|*.txt|Todos los archivos (*.*)|*.*",
                FileName = "robocopy_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".log"
            };
            if (dlg.ShowDialog(this) == true)
            {
                _tbLogFile.Text = dlg.FileName;
                if (_cmbLogMode.SelectedIndex == 0)
                {
                    _cmbLogMode.SelectedIndex = 3; // Default to /UNILOG
                    _cbTee.IsChecked = true;
                }
            }
        }

        private void OnSaveProfileClick(object sender, RoutedEventArgs e)
        {
            ReadUiIntoOptions();
            var dlg = new SaveFileDialog
            {
                Title = "Guardar perfil de Robocopy GUI",
                Filter = "Perfil Robocopy GUI (*.xml)|*.xml",
                FileName = "perfil_robocopy.xml"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    _options.SaveToFile(dlg.FileName);
                    MessageBox.Show("Perfil guardado correctamente.", "Guardar perfil", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar perfil:\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnLoadProfileClick(object sender, RoutedEventArgs e)
        {
            var dlg = new OpenFileDialog
            {
                Title = "Cargar perfil de Robocopy GUI",
                Filter = "Perfil Robocopy GUI (*.xml)|*.xml|Todos los archivos (*.*)|*.*"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    _options = RobocopyOptions.LoadFromFile(dlg.FileName);
                    SyncOptionsToUi();
                    UpdateCommandPreview();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("No se pudo cargar el perfil:\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnResetClick(object sender, RoutedEventArgs e)
        {
            _options.ApplySafeDefault();
            SyncOptionsToUi();
            UpdateCommandPreview();
        }

        private void OnCopyCommandClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Clipboard.SetText(_txtCommandPreview.Text);
                _btnCopyCmd.Content = "✅ Copiado";
                var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.5) };
                timer.Tick += delegate
                {
                    _btnCopyCmd.Content = "📋 Copiar";
                    timer.Stop();
                };
                timer.Start();
            }
            catch { }
        }

        private void OnExportConsoleClick(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Title = "Exportar salida de consola",
                Filter = "Archivo de texto (*.txt)|*.txt|Archivo de log (*.log)|*.log",
                FileName = "consola_robocopy_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".txt"
            };
            if (dlg.ShowDialog(this) == true)
            {
                try
                {
                    File.WriteAllText(dlg.FileName, _plainLogBuffer.ToString(), Encoding.UTF8);
                    MessageBox.Show("Consola exportada correctamente.", "Exportar consola", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar:\n" + ex.Message, "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OnWindowClosing(object sender, CancelEventArgs e)
        {
            if (_runner.State != RunnerState.Idle)
            {
                var res = MessageBox.Show(
                    "Hay una copia de Robocopy en curso (o pausada).\n\n¿Deseas detenerla de forma segura y cerrar la aplicación?",
                    "Confirmar cierre",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (res != MessageBoxResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                _runner.Stop();
            }
            _uiTimer.Stop();
        }

        private static string FormatTimeSpan(TimeSpan ts)
        {
            return string.Format("{0:00}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
        }
    }
}
