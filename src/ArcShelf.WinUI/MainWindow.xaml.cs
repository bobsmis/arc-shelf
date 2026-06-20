using System.Collections.ObjectModel;
using ArcShelf.Core.Models;
using ArcShelf.Core.Services;
using ArcShelf.Data.Sqlite;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace ArcShelf.WinUI;

public sealed partial class MainWindow : Window
{
    private static readonly string[] LegacyPlaceholderIds =
    [
        "star-bridge-workshop",
        "moss-hollow",
        "voltage-run",
        "ashen-circuit",
        "tideborne",
        "glass-signal"
    ];

    private readonly string _databasePath = ArcShelfDatabase.DefaultPath;
    private readonly SqliteGameRepository _gameRepository;
    private readonly SqliteLaunchLogRepository _launchLogRepository;
    private readonly GameLibraryService _library;
    private readonly LaunchService _launcher;
    private readonly GameFolderScanner _scanner = new();
    private readonly ArtworkAssetStore _artworkAssets;
    private GameRecord? _selectedGame;

    public ObservableCollection<GameTileViewModel> Games { get; } = [];
    public string GameCountText => Games.Count.ToString();
    public string LibrarySummaryText => $"共 {Games.Count} 款游戏";
    public Visibility EmptyStateVisibility => Games.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    public string SelectedTitle { get; private set; } = "暂无游戏";
    public string SelectedExecutable { get; private set; } = "添加游戏或扫描文件夹后，可在这里查看启动目标。";
    public string SelectedMetaText { get; private set; } = "未选择游戏";
    public string LastLaunchText { get; private set; } = "最近启动：无";
    public string StatusText { get; private set; } = "本地 SQLite 数据库已准备就绪。";
    public ImageSource? SelectedCoverImage { get; private set; }
    public ImageSource? SelectedBannerImage { get; private set; }
    public ImageSource? SelectedIconImage { get; private set; }
    public string ArtworkSummaryText { get; private set; } = "本地或网络";
    public Brush PalettePrimaryBrush { get; private set; } = new SolidColorBrush(ColorHelper.FromArgb(255, 31, 107, 255));
    public Brush PaletteSecondaryBrush { get; private set; } = new SolidColorBrush(ColorHelper.FromArgb(255, 99, 217, 135));
    public Brush PaletteBackgroundBrush { get; private set; } = new SolidColorBrush(ColorHelper.FromArgb(255, 17, 28, 45));
    public string EditTitle { get; set; } = "";
    public string EditType { get; set; } = "";
    public string EditEngine { get; set; } = "";
    public string EditStatus { get; set; } = "";
    public string EditExecutable { get; set; } = "";
    public string EditWorkingDirectory { get; set; } = "";
    public string EditSource { get; set; } = "";
    public string EditCover { get; set; } = "";
    public string EditBanner { get; set; } = "";
    public string EditIcon { get; set; } = "";

    public MainWindow()
    {
        InitializeComponent();

        _gameRepository = new SqliteGameRepository(_databasePath);
        _launchLogRepository = new SqliteLaunchLogRepository(_databasePath);
        _library = new GameLibraryService(_gameRepository);
        _launcher = new LaunchService(_gameRepository, _launchLogRepository);
        _artworkAssets = new ArtworkAssetStore(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "ArcShelf",
            "assets"));

        _ = InitializeAsync();
    }

    private async Task InitializeAsync()
    {
        try
        {
            await ArcShelfDatabase.EnsureSeededAsync(_databasePath);
            await RemoveLegacyPlaceholdersAsync();
            await LoadGamesAsync();
            ApplySelection(null, $"SQLite 数据库：{_databasePath}");
        }
        catch (Exception ex)
        {
            StatusText = $"启动失败：{ex.Message}";
        }

        Bindings.Update();
    }

    private async Task RemoveLegacyPlaceholdersAsync()
    {
        foreach (var id in LegacyPlaceholderIds)
        {
            await _library.DeleteAsync(id);
        }
    }

    private async Task LoadGamesAsync()
    {
        Games.Clear();
        var games = await _library.ListAsync();
        foreach (var game in games)
        {
            Games.Add(GameTileViewModel.FromGame(game));
        }
    }

    private async void GameGrid_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not GameTileViewModel game) return;
        _selectedGame = await _gameRepository.GetAsync(game.Id);
        ApplySelection(_selectedGame, _selectedGame is null ? "SQLite 中未找到所选游戏。" : $"配置：{_selectedGame.Profile}");
        Bindings.Update();
    }

    private async void AddGame_Click(object sender, RoutedEventArgs e)
    {
        var game = await _library.SaveAsync(GameLibraryService.CreateDefault());
        await LoadGamesAsync();
        ApplySelection(game, "已创建新游戏。请编辑信息并保存。");
        Bindings.Update();
    }

    private async void ScanFolder_Click(object sender, RoutedEventArgs e)
    {
        var folder = await PickFolderAsync();
        if (folder is null)
        {
            StatusText = "已取消文件夹扫描。";
            Bindings.Update();
            return;
        }

        try
        {
            var existing = (await _library.ListAsync())
                .Select(game => game.ExecutablePath)
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);
            var scanned = await _scanner.ScanAsync(folder);
            var imported = 0;
            GameRecord? firstImported = null;

            foreach (var game in scanned)
            {
                if (!existing.Add(game.ExecutablePath)) continue;
                var saved = await _library.SaveAsync(game);
                firstImported ??= saved;
                imported += 1;
            }

            await LoadGamesAsync();
            ApplySelection(firstImported, $"扫描到 {scanned.Count} 个启动目标，已导入 {imported} 个新游戏。");
        }
        catch (Exception ex)
        {
            StatusText = $"扫描失败：{ex.Message}";
        }

        Bindings.Update();
    }

    private async void BackupDatabase_Click(object sender, RoutedEventArgs e)
    {
        var backupPath = await PickBackupSavePathAsync();
        if (backupPath is null)
        {
            StatusText = "已取消数据库备份。";
            Bindings.Update();
            return;
        }

        try
        {
            await ArcShelfDatabase.BackupAsync(_databasePath, backupPath);
            StatusText = $"数据库已备份到 {backupPath}";
        }
        catch (Exception ex)
        {
            StatusText = $"备份失败：{ex.Message}";
        }

        Bindings.Update();
    }

    private async void RestoreDatabase_Click(object sender, RoutedEventArgs e)
    {
        var backupPath = await PickDatabaseOpenPathAsync();
        if (backupPath is null)
        {
            StatusText = "已取消数据库恢复。";
            Bindings.Update();
            return;
        }

        try
        {
            var preserved = await ArcShelfDatabase.RestoreAsync(_databasePath, backupPath);
            await RemoveLegacyPlaceholdersAsync();
            _selectedGame = null;
            await LoadGamesAsync();
            ApplySelection(null, preserved is null
                ? "数据库已恢复。"
                : $"数据库已恢复。原数据库已保留在 {preserved}");
        }
        catch (Exception ex)
        {
            StatusText = $"恢复失败：{ex.Message}";
        }

        Bindings.Update();
    }

    private async void Launch_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame is null)
        {
            StatusText = "请先选择游戏再启动。";
            Bindings.Update();
            return;
        }

        var result = await _launcher.LaunchAsync(_selectedGame.Id);
        StatusText = result.Status == "started"
            ? $"已启动进程 {result.ProcessId}。"
            : $"启动已阻止：{result.Message}";
        await LoadGamesAsync();
        Bindings.Update();
    }

    private async void SaveGame_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame is null)
        {
            StatusText = "请先选择游戏再保存。";
            Bindings.Update();
            return;
        }

        var updated = _selectedGame with
        {
            Title = string.IsNullOrWhiteSpace(EditTitle) ? _selectedGame.Title : EditTitle.Trim(),
            Type = string.IsNullOrWhiteSpace(EditType) ? _selectedGame.Type : EditType.Trim(),
            Engine = string.IsNullOrWhiteSpace(EditEngine) ? _selectedGame.Engine : EditEngine.Trim(),
            Status = string.IsNullOrWhiteSpace(EditStatus) ? _selectedGame.Status : EditStatus.Trim(),
            ExecutablePath = EditExecutable.Trim(),
            WorkingDirectory = EditWorkingDirectory.Trim(),
            Source = EditSource.Trim(),
            Artwork = _selectedGame.Artwork with
            {
                Cover = string.IsNullOrWhiteSpace(EditCover) ? _selectedGame.Artwork.Cover : EditCover.Trim(),
                Banner = string.IsNullOrWhiteSpace(EditBanner) ? _selectedGame.Artwork.Banner : EditBanner.Trim(),
                Icon = string.IsNullOrWhiteSpace(EditIcon) ? _selectedGame.Artwork.Icon : EditIcon.Trim()
            }
        };

        _selectedGame = await _library.SaveAsync(updated);
        await LoadGamesAsync();
        ApplySelection(_selectedGame, "更改已保存到 SQLite。");
        Bindings.Update();
    }

    private async void DeleteGame_Click(object sender, RoutedEventArgs e)
    {
        if (_selectedGame is null)
        {
            StatusText = "请先选择游戏再删除。";
            Bindings.Update();
            return;
        }

        await _library.DeleteAsync(_selectedGame.Id);
        _selectedGame = null;
        await LoadGamesAsync();
        ApplySelection(null, "已删除所选游戏。");
        Bindings.Update();
    }

    private async void ChooseExecutable_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickExecutableAsync();
        if (path is null)
        {
            StatusText = "已取消选择启动文件。";
            Bindings.Update();
            return;
        }

        EditExecutable = path;
        EditWorkingDirectory = Path.GetDirectoryName(path) ?? EditWorkingDirectory;
        SelectedExecutable = path;
        StatusText = "已选择启动文件。请保存更改以写入数据库。";
        Bindings.Update();
    }

    private async void ChooseWorkingDirectory_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickFolderAsync();
        if (path is null)
        {
            StatusText = "已取消选择工作目录。";
            Bindings.Update();
            return;
        }

        EditWorkingDirectory = path;
        StatusText = "已选择工作目录。请保存更改以写入数据库。";
        Bindings.Update();
    }

    private async void ChooseSourceFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = await PickFolderAsync();
        if (path is null)
        {
            StatusText = "已取消选择来源文件夹。";
            Bindings.Update();
            return;
        }

        EditSource = path;
        StatusText = "已选择来源文件夹。请保存更改以写入数据库。";
        Bindings.Update();
    }

    private async void ImportCover_Click(object sender, RoutedEventArgs e)
    {
        await ImportArtworkAsync("cover");
    }

    private async void ImportBanner_Click(object sender, RoutedEventArgs e)
    {
        await ImportArtworkAsync("banner");
    }

    private async void ImportIcon_Click(object sender, RoutedEventArgs e)
    {
        await ImportArtworkAsync("icon");
    }

    private async Task ImportArtworkAsync(string slot)
    {
        if (_selectedGame is null)
        {
            StatusText = "请先选择游戏再导入美术资源。";
            Bindings.Update();
            return;
        }

        var sourcePath = await PickArtworkAsync();
        if (sourcePath is null)
        {
            StatusText = "已取消导入美术资源。";
            Bindings.Update();
            return;
        }

        try
        {
            var storedPath = await _artworkAssets.ImportAsync(_selectedGame.Id, slot, sourcePath);
            var artwork = slot switch
            {
                "cover" => _selectedGame.Artwork with { Cover = storedPath },
                "banner" => _selectedGame.Artwork with { Banner = storedPath },
                "icon" => _selectedGame.Artwork with { Icon = storedPath },
                _ => _selectedGame.Artwork
            };

            _selectedGame = await _library.SaveAsync(_selectedGame with { Artwork = artwork });
            await LoadGamesAsync();
            ApplySelection(_selectedGame, $"已导入{SlotLabel(slot)}。");
            Bindings.Update();
        }
        catch (Exception ex)
        {
            StatusText = $"美术资源导入失败：{ex.Message}";
            Bindings.Update();
        }
    }

    private void ApplySelection(GameRecord? game, string status)
    {
        _selectedGame = game;
        SelectedTitle = game?.Title ?? "暂无游戏";
        SelectedExecutable = game?.ExecutablePath ?? "添加游戏或扫描文件夹后，可在这里查看启动目标。";
        SelectedMetaText = game is null ? "未选择游戏" : $"{game.Type} / {game.Engine} / {game.Status}";
        LastLaunchText = $"最近启动：{game?.LastLaunch ?? "无"}";
        SelectedCoverImage = game is null ? null : GameTileViewModel.ImageFromSource(game.Artwork.Cover);
        SelectedBannerImage = game is null ? null : GameTileViewModel.ImageFromSource(game.Artwork.Banner);
        SelectedIconImage = game is null ? null : GameTileViewModel.ImageFromSource(game.Artwork.Icon);
        ArtworkSummaryText = game is null ? "本地或网络" : $"{ArtworkSourceLabel(game.Artwork.Cover)} / {ArtworkSourceLabel(game.Artwork.Banner)} / {ArtworkSourceLabel(game.Artwork.Icon)}";
        PalettePrimaryBrush = new SolidColorBrush(GameTileViewModel.ColorFromPalette(game?.Artwork.PalettePrimary ?? "#1F6BFF"));
        PaletteSecondaryBrush = new SolidColorBrush(GameTileViewModel.ColorFromPalette(game?.Artwork.PaletteSecondary ?? "#63D987"));
        PaletteBackgroundBrush = new SolidColorBrush(GameTileViewModel.ColorFromPalette(game?.Artwork.PaletteBackground ?? "#111C2D"));
        StatusText = status;
        EditTitle = game?.Title ?? "";
        EditType = game?.Type ?? "";
        EditEngine = game?.Engine ?? "";
        EditStatus = game?.Status ?? "";
        EditExecutable = game?.ExecutablePath ?? "";
        EditWorkingDirectory = game?.WorkingDirectory ?? "";
        EditSource = game?.Source ?? "";
        EditCover = game?.Artwork.Cover ?? "";
        EditBanner = game?.Artwork.Banner ?? "";
        EditIcon = game?.Artwork.Icon ?? "";
    }

    private async Task<string?> PickExecutableAsync()
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.ComputerFolder
        };
        picker.FileTypeFilter.Add(".exe");
        picker.FileTypeFilter.Add(".bat");
        picker.FileTypeFilter.Add(".cmd");
        picker.FileTypeFilter.Add(".url");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private async Task<string?> PickFolderAsync()
    {
        var picker = new FolderPicker
        {
            SuggestedStartLocation = PickerLocationId.ComputerFolder
        };
        picker.FileTypeFilter.Add("*");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var folder = await picker.PickSingleFolderAsync();
        return folder?.Path;
    }

    private async Task<string?> PickBackupSavePathAsync()
    {
        var picker = new FileSavePicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
            SuggestedFileName = $"arc-shelf-backup-{DateTimeOffset.Now:yyyyMMdd-HHmmss}"
        };
        picker.FileTypeChoices.Add("SQLite 数据库", [".db"]);
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var file = await picker.PickSaveFileAsync();
        return file?.Path;
    }

    private async Task<string?> PickArtworkAsync()
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.PicturesLibrary
        };
        picker.FileTypeFilter.Add(".png");
        picker.FileTypeFilter.Add(".jpg");
        picker.FileTypeFilter.Add(".jpeg");
        picker.FileTypeFilter.Add(".webp");
        picker.FileTypeFilter.Add(".gif");
        picker.FileTypeFilter.Add(".ico");
        picker.FileTypeFilter.Add(".svg");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private async Task<string?> PickDatabaseOpenPathAsync()
    {
        var picker = new FileOpenPicker
        {
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary
        };
        picker.FileTypeFilter.Add(".db");
        InitializeWithWindow.Initialize(picker, WindowNative.GetWindowHandle(this));

        var file = await picker.PickSingleFileAsync();
        return file?.Path;
    }

    private static string SlotLabel(string slot)
    {
        return slot switch
        {
            "cover" => "封面",
            "banner" => "横幅",
            "icon" => "图标",
            _ => "美术资源"
        };
    }

    private static string ArtworkSourceLabel(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return "未设置";
        return Uri.TryCreate(value, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            ? "网络"
            : "本地";
    }
}

public sealed class GameTileViewModel
{
    public string Id { get; set; } = "";
    public string Title { get; set; } = "";
    public string Type { get; set; } = "";
    public string Engine { get; set; } = "";
    public string Status { get; set; } = "";
    public string PlayTime { get; set; } = "";
    public string LastLaunch { get; set; } = "";
    public string ExecutablePath { get; set; } = "";
    public Brush BackgroundBrush { get; set; } = new SolidColorBrush(Colors.Transparent);
    public ImageSource? CoverImage { get; set; }

    public GameTileViewModel()
    {
    }

    public GameTileViewModel(
        string id,
        string title,
        string type,
        string engine,
        string status,
        string playTime,
        string lastLaunch,
        string executablePath,
        Brush backgroundBrush,
        ImageSource? coverImage = null)
    {
        Id = id;
        Title = title;
        Type = type;
        Engine = engine;
        Status = status;
        PlayTime = playTime;
        LastLaunch = lastLaunch;
        ExecutablePath = executablePath;
        BackgroundBrush = backgroundBrush;
        CoverImage = coverImage;
    }

    public static GameTileViewModel FromGame(GameRecord game)
    {
        return new GameTileViewModel(
            game.Id,
            game.Title,
            game.Type,
            game.Engine,
            game.Status,
            game.PlayTime,
            game.LastLaunch,
            game.ExecutablePath,
            new SolidColorBrush(ColorFromPalette(game.Artwork.PaletteBackground)),
            ImageFromSource(game.Artwork.Cover));
    }

    public static Windows.UI.Color ColorFromPalette(string value)
    {
        if (value.Length == 7 && value[0] == '#')
        {
            return ColorHelper.FromArgb(
                255,
                Convert.ToByte(value[1..3], 16),
                Convert.ToByte(value[3..5], 16),
                Convert.ToByte(value[5..7], 16));
        }

        return ColorHelper.FromArgb(255, 17, 28, 45);
    }

    public static ImageSource? ImageFromSource(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return null;
        if (Uri.TryCreate(path, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return new BitmapImage(uri);
        }

        if (!Path.IsPathFullyQualified(path) || !File.Exists(path)) return null;

        return new BitmapImage(new Uri(path));
    }
}
