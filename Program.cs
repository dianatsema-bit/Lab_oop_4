using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab_oop_4
{
    public abstract class BaseGame
    {
        private static int s_globalGameId = 1;

        public int GameId { get; }
        public string OpponentName { get; }
        public string GameTypeName { get; }

        protected BaseGame(string opponentName, string gameTypeName)
        {
            if (string.IsNullOrWhiteSpace(opponentName))
            {
                throw new ArgumentException("Ім'я суперника не може бути порожнім.", nameof(opponentName));
            }

            GameId = s_globalGameId++;
            OpponentName = opponentName;
            GameTypeName = gameTypeName;
        }

        public abstract int GetRatingForGame(int currentRating);
    }

    public class StandardGame : BaseGame
    {
        private readonly int _baseRating;

        public StandardGame(string opponentName, int baseRating)
            : base(opponentName, "Стандартна")
        {
            if (baseRating < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseRating), "Рейтинг гри не може бути від'ємним.");
            }

            _baseRating = baseRating;
        }

        public override int GetRatingForGame(int currentRating) => _baseRating;
    }

    public class TrainingGame : BaseGame
    {
        public TrainingGame(string opponentName)
            : base(opponentName, "Тренувальна")
        {
        }

        public override int GetRatingForGame(int currentRating) => 0;
    }

    public class SingleRatedGame : BaseGame
    {
        private readonly int _baseRating;

        public SingleRatedGame(string opponentName, int baseRating)
            : base(opponentName, "Одноосібний рейтинг")
        {
            if (baseRating < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseRating), "Рейтинг гри не може бути від'ємним.");
            }

            _baseRating = baseRating;
        }

        public override int GetRatingForGame(int currentRating) => Math.Max(1, _baseRating / 2);
    }

    public static class GameFactory
    {
        public static BaseGame CreateStandardGame(string opponentName, int rating)
        {
            StandardGame game = new StandardGame(opponentName, rating);
            return (BaseGame)game;
        }

        public static BaseGame CreateTrainingGame(string opponentName)
        {
            TrainingGame game = new TrainingGame(opponentName);
            return (BaseGame)game;
        }

        public static BaseGame CreateSingleRatedGame(string opponentName, int rating)
        {
            SingleRatedGame game = new SingleRatedGame(opponentName, rating);
            return (BaseGame)game;
        }
    }

    public record GameHistoryEntry(int GameId, string OpponentName, string GameTypeName, bool IsWin, int RatingChange);

    public abstract class GameAccount
    {
        private readonly List<GameHistoryEntry> _gameHistory = new List<GameHistoryEntry>();

        public int Id { get; internal set; }
        public string UserName { get; }
        public int CurrentRating { get; protected set; }
        public int WinStreak { get; protected set; }
        public int GamesCount => _gameHistory.Count;
        public abstract string AccountTypeName { get; }

        protected GameAccount(string userName, int initialRating = 100, int id = 0)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new ArgumentException("Ім'я гравця не може бути порожнім.", nameof(userName));
            }

            if (initialRating < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(initialRating), "Початковий рейтинг не може бути менше 1.");
            }

            Id = id;
            UserName = userName;
            CurrentRating = initialRating;
            WinStreak = 0;
        }

        protected virtual int CalculateWinPoints(BaseGame game) => game.GetRatingForGame(CurrentRating);

        protected virtual int CalculateLosePoints(BaseGame game) => game.GetRatingForGame(CurrentRating);

        public int WinGame(BaseGame game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game), "Об'єкт гри не може бути null.");
            }

            BaseGame baseGame = game;
            int points = CalculateWinPoints(baseGame);
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), "Нараховані бали не можуть бути від'ємними.");
            }

            CurrentRating += points;
            WinStreak++;

            _gameHistory.Add(new GameHistoryEntry(
                baseGame.GameId,
                baseGame.OpponentName,
                baseGame.GameTypeName,
                IsWin: true,
                RatingChange: points
            ));

            return points;
        }

        public int LoseGame(BaseGame game)
        {
            if (game == null)
            {
                throw new ArgumentNullException(nameof(game), "Об'єкт гри не може бути null.");
            }

            BaseGame baseGame = game;
            int penalty = CalculateLosePoints(baseGame);
            if (penalty < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(penalty), "Штрафні бали не можуть бути від'ємними.");
            }

            CurrentRating -= penalty;
            if (CurrentRating < 1)
            {
                CurrentRating = 1;
            }

            WinStreak = 0;

            _gameHistory.Add(new GameHistoryEntry(
                baseGame.GameId,
                baseGame.OpponentName,
                baseGame.GameTypeName,
                IsWin: false,
                RatingChange: penalty
            ));

            return penalty;
        }

        public void WinGame(string opponentName, int rating)
        {
            WinGame(GameFactory.CreateStandardGame(opponentName, rating));
        }

        public void LoseGame(string opponentName, int rating)
        {
            LoseGame(GameFactory.CreateStandardGame(opponentName, rating));
        }

        public void GetStats()
        {
            Console.WriteLine($"Статистика гравця #{Id} {UserName} [{AccountTypeName}]:");
            Console.WriteLine($"Поточний рейтинг: {CurrentRating} | Серія перемог: {WinStreak} | Всього ігор: {GamesCount}");
            Console.WriteLine("Історія ігор:");

            if (_gameHistory.Count == 0)
            {
                Console.WriteLine("  Ігор ще не було.");
            }
            else
            {
                foreach (var entry in _gameHistory)
                {
                    string res = entry.IsWin ? "перемога" : "поразка";
                    string sign = entry.IsWin ? "+" : "-";
                    Console.WriteLine($"  Гра #{entry.GameId} [{entry.GameTypeName}] проти {entry.OpponentName}: {res} ({sign}{entry.RatingChange} балів)");
                }
            }

            Console.WriteLine();
        }
    }

    public class StandardGameAccount : GameAccount
    {
        public override string AccountTypeName => "Стандартний";

        public StandardGameAccount(string userName, int initialRating = 100, int id = 0)
            : base(userName, initialRating, id)
        {
        }
    }

    public class ReducedPenaltyGameAccount : GameAccount
    {
        public override string AccountTypeName => "Знижений штраф";

        public ReducedPenaltyGameAccount(string userName, int initialRating = 100, int id = 0)
            : base(userName, initialRating, id)
        {
        }

        protected override int CalculateLosePoints(BaseGame game)
        {
            int basePenalty = base.CalculateLosePoints(game);
            return basePenalty / 2;
        }
    }

    public class StreakBonusGameAccount : GameAccount
    {
        public override string AccountTypeName => "Бонус за серію";

        public StreakBonusGameAccount(string userName, int initialRating = 100, int id = 0)
            : base(userName, initialRating, id)
        {
        }

        protected override int CalculateWinPoints(BaseGame game)
        {
            int basePoints = base.CalculateWinPoints(game);
            if (basePoints == 0)
            {
                return 0;
            }

            int bonus = (WinStreak + 1) * 5;
            return basePoints + bonus;
        }
    }

    public class AccountEntity
    {
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string AccountType { get; set; } = string.Empty;
        public int CurrentRating { get; set; }
        public int WinStreak { get; set; }
    }

    public class GameEntity
    {
        public int Id { get; set; }
        public int PlayerId { get; set; }
        public string OpponentName { get; set; } = string.Empty;
        public string GameType { get; set; } = string.Empty;
        public bool IsWin { get; set; }
        public int RatingChange { get; set; }
    }

    public class AppDbContext
    {
        public List<AccountEntity> Accounts { get; } = new List<AccountEntity>();
        public List<GameEntity> Games { get; } = new List<GameEntity>();

        public AppDbContext()
        {
            Accounts.Add(new AccountEntity
            {
                Id = 1,
                UserName = "Олександр",
                AccountType = "Стандартний",
                CurrentRating = 120,
                WinStreak = 0
            });

            Accounts.Add(new AccountEntity
            {
                Id = 2,
                UserName = "Марія",
                AccountType = "Знижений штраф",
                CurrentRating = 120,
                WinStreak = 0
            });

            Games.Add(new GameEntity
            {
                Id = 1,
                PlayerId = 1,
                OpponentName = "Марія",
                GameType = "Стандартна",
                IsWin = true,
                RatingChange = 20
            });

            Games.Add(new GameEntity
            {
                Id = 2,
                PlayerId = 2,
                OpponentName = "Олександр",
                GameType = "Стандартна",
                IsWin = false,
                RatingChange = 10
            });
        }
    }

    public interface IAccountRepository
    {
        void Create(AccountEntity entity);
        IEnumerable<AccountEntity> ReadAll();
        AccountEntity? ReadById(int id);
        void Update(AccountEntity entity);
        void Delete(int id);
    }

    public interface IGameRepository
    {
        void Create(GameEntity entity);
        IEnumerable<GameEntity> ReadAll();
        GameEntity? ReadById(int id);
        IEnumerable<GameEntity> ReadByPlayerId(int playerId);
        void Update(GameEntity entity);
        void Delete(int id);
    }

    public class AccountRepository : IAccountRepository
    {
        private readonly AppDbContext _context;

        public AccountRepository(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public void Create(AccountEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            int nextId = _context.Accounts.Count == 0
                ? 1
                : _context.Accounts.Max(a => a.Id) + 1;

            entity.Id = nextId;
            _context.Accounts.Add(entity);
        }

        public IEnumerable<AccountEntity> ReadAll() => _context.Accounts;

        public AccountEntity? ReadById(int id) => _context.Accounts.FirstOrDefault(a => a.Id == id);

        public void Update(AccountEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            var existing = _context.Accounts.FirstOrDefault(a => a.Id == entity.Id);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Акаунт з Id={entity.Id} не знайдено.");
            }

            existing.UserName = entity.UserName;
            existing.AccountType = entity.AccountType;
            existing.CurrentRating = entity.CurrentRating;
            existing.WinStreak = entity.WinStreak;
        }

        public void Delete(int id)
        {
            var existing = _context.Accounts.FirstOrDefault(a => a.Id == id);
            if (existing != null)
            {
                _context.Accounts.Remove(existing);
            }
        }
    }

    public class GameRepository : IGameRepository
    {
        private readonly AppDbContext _context;

        public GameRepository(AppDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public void Create(GameEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            int nextId = _context.Games.Count == 0
                ? 1
                : _context.Games.Max(g => g.Id) + 1;

            entity.Id = nextId;
            _context.Games.Add(entity);
        }

        public IEnumerable<GameEntity> ReadAll() => _context.Games;

        public GameEntity? ReadById(int id) => _context.Games.FirstOrDefault(g => g.Id == id);

        public IEnumerable<GameEntity> ReadByPlayerId(int playerId) =>
            _context.Games.Where(g => g.PlayerId == playerId);

        public void Update(GameEntity entity)
        {
            if (entity == null) throw new ArgumentNullException(nameof(entity));

            var existing = _context.Games.FirstOrDefault(g => g.Id == entity.Id);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Гру з Id={entity.Id} не знайдено.");
            }

            existing.PlayerId = entity.PlayerId;
            existing.OpponentName = entity.OpponentName;
            existing.GameType = entity.GameType;
            existing.IsWin = entity.IsWin;
            existing.RatingChange = entity.RatingChange;
        }

        public void Delete(int id)
        {
            var existing = _context.Games.FirstOrDefault(g => g.Id == id);
            if (existing != null)
            {
                _context.Games.Remove(existing);
            }
        }
    }

    public interface IAccountService
    {
        GameAccount CreateAccount(string accountType, string userName, int initialRating = 100);
        IEnumerable<AccountEntity> ReadAccounts();
        AccountEntity? ReadAccountById(int id);
        AccountEntity? ReadAccountByName(string userName);
        GameAccount? GetDomainAccountById(int id);
        GameAccount? GetDomainAccountByName(string userName);
        void SyncAccountToDb(GameAccount account);
    }

    public interface IGameService
    {
        void PlayGame(GameAccount player, BaseGame game, bool isWin);
        IEnumerable<GameEntity> ReadGames();
        IEnumerable<GameEntity> ReadPlayerGamesByPlayerId(int playerId);
    }

    public class AccountService : IAccountService
    {
        private readonly IAccountRepository _accountRepository;
        private readonly Dictionary<int, GameAccount> _activeAccounts = new Dictionary<int, GameAccount>();

        public AccountService(IAccountRepository accountRepository)
        {
            _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));

            foreach (var entity in _accountRepository.ReadAll())
            {
                _activeAccounts[entity.Id] = BuildAccountFromEntity(entity);
            }
        }

        public GameAccount CreateAccount(string accountType, string userName, int initialRating = 100)
        {
            GameAccount account = accountType switch
            {
                "1" or "Standard" or "Стандартний" => new StandardGameAccount(userName, initialRating),
                "2" or "ReducedPenalty" or "Знижений штраф" => new ReducedPenaltyGameAccount(userName, initialRating),
                "3" or "StreakBonus" or "Бонус за серію" => new StreakBonusGameAccount(userName, initialRating),
                _ => throw new ArgumentException($"Невідомий тип акаунта: {accountType}", nameof(accountType))
            };

            var dbEntity = new AccountEntity
            {
                UserName = account.UserName,
                AccountType = account.AccountTypeName,
                CurrentRating = account.CurrentRating,
                WinStreak = account.WinStreak
            };

            _accountRepository.Create(dbEntity);
            account.Id = dbEntity.Id;
            _activeAccounts[account.Id] = account;

            return account;
        }

        public IEnumerable<AccountEntity> ReadAccounts() => _accountRepository.ReadAll();

        public AccountEntity? ReadAccountById(int id) => _accountRepository.ReadById(id);

        public AccountEntity? ReadAccountByName(string userName) =>
            _accountRepository.ReadAll()
                .FirstOrDefault(a => string.Equals(a.UserName, userName, StringComparison.OrdinalIgnoreCase));

        public GameAccount? GetDomainAccountById(int id)
        {
            if (_activeAccounts.TryGetValue(id, out var acc))
            {
                return acc;
            }

            var entity = _accountRepository.ReadById(id);
            if (entity == null) return null;

            var created = BuildAccountFromEntity(entity);
            _activeAccounts[created.Id] = created;
            return created;
        }

        public GameAccount? GetDomainAccountByName(string userName)
        {
            var entity = ReadAccountByName(userName);
            return entity == null ? null : GetDomainAccountById(entity.Id);
        }

        public void SyncAccountToDb(GameAccount account)
        {
            if (account == null) throw new ArgumentNullException(nameof(account));

            var entity = new AccountEntity
            {
                Id = account.Id,
                UserName = account.UserName,
                AccountType = account.AccountTypeName,
                CurrentRating = account.CurrentRating,
                WinStreak = account.WinStreak
            };

            _accountRepository.Update(entity);
            _activeAccounts[account.Id] = account;
        }

        private static GameAccount BuildAccountFromEntity(AccountEntity entity)
        {
            GameAccount acc = entity.AccountType switch
            {
                "Знижений штраф" => new ReducedPenaltyGameAccount(entity.UserName, entity.CurrentRating, entity.Id),
                "Бонус за серію" => new StreakBonusGameAccount(entity.UserName, entity.CurrentRating, entity.Id),
                _ => new StandardGameAccount(entity.UserName, entity.CurrentRating, entity.Id)
            };
            return acc;
        }
    }

    public class GameService : IGameService
    {
        private readonly IGameRepository _gameRepository;
        private readonly IAccountRepository _accountRepository;

        public GameService(IGameRepository gameRepository, IAccountRepository accountRepository)
        {
            _gameRepository = gameRepository ?? throw new ArgumentNullException(nameof(gameRepository));
            _accountRepository = accountRepository ?? throw new ArgumentNullException(nameof(accountRepository));
        }

        public void PlayGame(GameAccount player, BaseGame game, bool isWin)
        {
            if (player == null) throw new ArgumentNullException(nameof(player));
            if (game == null) throw new ArgumentNullException(nameof(game));

            int ratingDelta = isWin ? player.WinGame(game) : player.LoseGame(game);

            var gameEntity = new GameEntity
            {
                PlayerId = player.Id,
                OpponentName = game.OpponentName,
                GameType = game.GameTypeName,
                IsWin = isWin,
                RatingChange = ratingDelta
            };

            _gameRepository.Create(gameEntity);

            var accountEntity = _accountRepository.ReadById(player.Id);
            if (accountEntity != null)
            {
                accountEntity.CurrentRating = player.CurrentRating;
                accountEntity.WinStreak = player.WinStreak;
                _accountRepository.Update(accountEntity);
            }
        }

        public IEnumerable<GameEntity> ReadGames() => _gameRepository.ReadAll();

        public IEnumerable<GameEntity> ReadPlayerGamesByPlayerId(int playerId) =>
            _gameRepository.ReadByPlayerId(playerId);
    }

    public interface IConsoleCommand
    {
        string CommandKey { get; }
        string GetDescription();
        void Execute();
    }

    public class ShowPlayersCommand : IConsoleCommand
    {
        private readonly IAccountService _accountService;

        public string CommandKey => "players";

        public ShowPlayersCommand(IAccountService accountService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public string GetDescription() => "Показати список усіх гравців з бази даних";

        public void Execute()
        {
            Console.WriteLine("=== СПИСОК ГРАВЦІВ У БД ===");
            var players = _accountService.ReadAccounts().ToList();
            if (players.Count == 0)
            {
                Console.WriteLine("Гравців у базі поки немає.");
                return;
            }

            foreach (var p in players)
            {
                Console.WriteLine($"ID: {p.Id} | Ім'я: {p.UserName} | Тип: {p.AccountType} | Рейтинг: {p.CurrentRating} | Серія: {p.WinStreak}");
            }
            Console.WriteLine();
        }
    }

    public class AddPlayerCommand : IConsoleCommand
    {
        private readonly IAccountService _accountService;

        public string CommandKey => "add-player";

        public AddPlayerCommand(IAccountService accountService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
        }

        public string GetDescription() => "Додати нового гравця з вибором типу акаунта та стартового рейтингу";

        public void Execute()
        {
            Console.WriteLine("=== ДОДАВАННЯ НОВОГО ГРАВЦЯ ===");
            Console.Write("Введіть ім'я гравця: ");
            string name = (Console.ReadLine() ?? string.Empty).Trim();

            Console.WriteLine("Оберіть тип акаунта:");
            Console.WriteLine("  1 - Стандартний");
            Console.WriteLine("  2 - Знижений штраф (при поразці знімається вдвічі менше балів)");
            Console.WriteLine("  3 - Бонус за серію (додаткові бали за серію перемог)");
            Console.Write("Ваш вибір (1/2/3): ");
            string typeChoice = (Console.ReadLine() ?? "1").Trim();

            Console.Write("Початковий рейтинг (за замовчуванням 100): ");
            string ratingInput = (Console.ReadLine() ?? string.Empty).Trim();
            int initialRating = string.IsNullOrEmpty(ratingInput) ? 100 : int.Parse(ratingInput);

            GameAccount created = _accountService.CreateAccount(typeChoice, name, initialRating);
            Console.WriteLine($"Гравця додано! ID: {created.Id}, Ім'я: {created.UserName}, Тип: {created.AccountTypeName}, Рейтинг: {created.CurrentRating}\n");
        }
    }

    public class PlayerStatsCommand : IConsoleCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public string CommandKey => "stats";

        public PlayerStatsCommand(IAccountService accountService, IGameService gameService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _gameService = gameService ?? throw new ArgumentNullException(nameof(gameService));
        }

        public string GetDescription() => "Вивести статистику конкретного гравця (пошук за ID або ім'ям)";

        public void Execute()
        {
            Console.WriteLine("=== СТАТИСТИКА ГРАВЦЯ ===");
            Console.Write("Введіть ID або ім'я гравця: ");
            string query = (Console.ReadLine() ?? string.Empty).Trim();

            AccountEntity? entity = int.TryParse(query, out int id)
                ? _accountService.ReadAccountById(id)
                : _accountService.ReadAccountByName(query);

            if (entity == null)
            {
                Console.WriteLine($"Гравця '{query}' не знайдено в базі даних.\n");
                return;
            }

            var games = _gameService.ReadPlayerGamesByPlayerId(entity.Id).ToList();
            Console.WriteLine($"ID: {entity.Id} | Ім'я: {entity.UserName} | Тип: {entity.AccountType}");
            Console.WriteLine($"Поточний рейтинг: {entity.CurrentRating} | Серія перемог: {entity.WinStreak} | Записів ігор у БД: {games.Count}");

            if (games.Count == 0)
            {
                Console.WriteLine("  Ігор у базі для цього гравця ще немає.");
            }
            else
            {
                foreach (var g in games)
                {
                    string res = g.IsWin ? "Перемога" : "Поразка";
                    string sign = g.IsWin ? "+" : "-";
                    Console.WriteLine($"  Гра #{g.Id} [{g.GameType}] проти {g.OpponentName}: {res} ({sign}{g.RatingChange} балів)");
                }
            }
            Console.WriteLine();
        }
    }

    public class PlayGameCommand : IConsoleCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public string CommandKey => "play";

        public PlayGameCommand(IAccountService accountService, IGameService gameService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _gameService = gameService ?? throw new ArgumentNullException(nameof(gameService));
        }

        public string GetDescription() => "Зіграти гру (гравець, суперник, тип гри, рейтинг, результат)";

        public void Execute()
        {
            Console.WriteLine("=== ПРОВЕДЕННЯ ГРИ ===");
            Console.Write("Введіть ID або ім'я гравця: ");
            string playerInput = (Console.ReadLine() ?? string.Empty).Trim();

            GameAccount? player = int.TryParse(playerInput, out int pId)
                ? _accountService.GetDomainAccountById(pId)
                : _accountService.GetDomainAccountByName(playerInput);

            if (player == null)
            {
                Console.WriteLine($"Гравця '{playerInput}' не знайдено.\n");
                return;
            }

            Console.Write("Введіть ID або ім'я суперника: ");
            string oppInput = (Console.ReadLine() ?? string.Empty).Trim();
            AccountEntity? oppEntity = int.TryParse(oppInput, out int oId)
                ? _accountService.ReadAccountById(oId)
                : _accountService.ReadAccountByName(oppInput);
            string opponentName = oppEntity != null ? oppEntity.UserName : oppInput;

            Console.WriteLine("Оберіть тип гри:");
            Console.WriteLine("  1 - Стандартна");
            Console.WriteLine("  2 - Тренувальна (0 балів)");
            Console.WriteLine("  3 - Одноосібний рейтинг (половина рейтингу)");
            Console.Write("Ваш вибір (1/2/3): ");
            string gameType = (Console.ReadLine() ?? "1").Trim();

            int rating = 0;
            if (gameType != "2")
            {
                Console.Write("Введіть рейтинг гри: ");
                rating = int.Parse((Console.ReadLine() ?? "0").Trim());
            }

            Console.Write("Результат для гравця (w - перемога / l - поразка): ");
            string winInput = (Console.ReadLine() ?? "w").Trim().ToLowerInvariant();
            bool isWin = winInput == "w" || winInput == "win" || winInput == "1" || winInput == "так";

            BaseGame game = gameType switch
            {
                "2" => GameFactory.CreateTrainingGame(opponentName),
                "3" => GameFactory.CreateSingleRatedGame(opponentName, rating),
                _ => GameFactory.CreateStandardGame(opponentName, rating)
            };

            _gameService.PlayGame(player, game, isWin);
            Console.WriteLine($"Гру завершено та записано в БД! Новий рейтинг гравця {player.UserName}: {player.CurrentRating}\n");
        }
    }

    public class PlayerGamesCommand : IConsoleCommand
    {
        private readonly IAccountService _accountService;
        private readonly IGameService _gameService;

        public string CommandKey => "player-games";

        public PlayerGamesCommand(IAccountService accountService, IGameService gameService)
        {
            _accountService = accountService ?? throw new ArgumentNullException(nameof(accountService));
            _gameService = gameService ?? throw new ArgumentNullException(nameof(gameService));
        }

        public string GetDescription() => "Вивести список ігор конкретного гравця (за ID або ім'ям)";

        public void Execute()
        {
            Console.Write("Введіть ID або ім'я гравця: ");
            string input = (Console.ReadLine() ?? string.Empty).Trim();

            AccountEntity? player = int.TryParse(input, out int id)
                ? _accountService.ReadAccountById(id)
                : _accountService.ReadAccountByName(input);

            if (player == null)
            {
                Console.WriteLine($"Гравця '{input}' не знайдено.\n");
                return;
            }

            Console.WriteLine($"=== ІГРИ ГРАВЦЯ {player.UserName} (ID={player.Id}) ===");
            var games = _gameService.ReadPlayerGamesByPlayerId(player.Id).ToList();
            if (games.Count == 0)
            {
                Console.WriteLine("Ігор немає.");
            }
            else
            {
                foreach (var g in games)
                {
                    string res = g.IsWin ? "Перемога" : "Поразка";
                    Console.WriteLine($"Гра #{g.Id} [{g.GameType}] проти {g.OpponentName}: {res} ({g.RatingChange} балів)");
                }
            }
            Console.WriteLine();
        }
    }

    public class AllGamesCommand : IConsoleCommand
    {
        private readonly IGameService _gameService;

        public string CommandKey => "games";

        public AllGamesCommand(IGameService gameService)
        {
            _gameService = gameService ?? throw new ArgumentNullException(nameof(gameService));
        }

        public string GetDescription() => "Вивести список усіх ігор з бази даних";

        public void Execute()
        {
            Console.WriteLine("=== УСІ ІГРИ В БД ===");
            var games = _gameService.ReadGames().ToList();
            if (games.Count == 0)
            {
                Console.WriteLine("Ігор у базі немає.");
            }
            else
            {
                foreach (var g in games)
                {
                    string res = g.IsWin ? "Перемога" : "Поразка";
                    Console.WriteLine($"Гра #{g.Id} | PlayerId={g.PlayerId} | [{g.GameType}] проти {g.OpponentName}: {res} ({g.RatingChange} балів)");
                }
            }
            Console.WriteLine();
        }
    }

    internal class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            Console.InputEncoding = System.Text.Encoding.UTF8;

            AppDbContext dbContext = new AppDbContext();
            IAccountRepository accountRepository = new AccountRepository(dbContext);
            IGameRepository gameRepository = new GameRepository(dbContext);

            IAccountService accountService = new AccountService(accountRepository);
            IGameService gameService = new GameService(gameRepository, accountRepository);

            Dictionary<string, IConsoleCommand> commands = new Dictionary<string, IConsoleCommand>(StringComparer.OrdinalIgnoreCase)
            {
                ["players"] = new ShowPlayersCommand(accountService),
                ["add-player"] = new AddPlayerCommand(accountService),
                ["stats"] = new PlayerStatsCommand(accountService, gameService),
                ["play"] = new PlayGameCommand(accountService, gameService),
                ["player-games"] = new PlayerGamesCommand(accountService, gameService),
                ["games"] = new AllGamesCommand(gameService)
            };

            GameAccount p3 = accountService.CreateAccount("StreakBonus", "Дмитро", 100);
            GameAccount p4 = accountService.CreateAccount("Standard", "Олена", 110);

            gameService.PlayGame(p3, GameFactory.CreateStandardGame("Марія", 25), isWin: true);
            gameService.PlayGame(p3, GameFactory.CreateStandardGame("Олена", 20), isWin: true);
            gameService.PlayGame(p4, GameFactory.CreateTrainingGame("Дмитро"), isWin: true);
            gameService.PlayGame(p4, GameFactory.CreateSingleRatedGame("Олександр", 30), isWin: false);

            Console.WriteLine("Система керування через команди запущена!");
            PrintCommands(commands);

            while (true)
            {
                Console.Write("Введіть команду (або 'help' / 'exit'): ");
                string input = (Console.ReadLine() ?? string.Empty).Trim();

                if (string.IsNullOrEmpty(input)) continue;
                if (input.Equals("exit", StringComparison.OrdinalIgnoreCase)) break;
                if (input.Equals("help", StringComparison.OrdinalIgnoreCase))
                {
                    PrintCommands(commands);
                    continue;
                }

                if (commands.TryGetValue(input, out IConsoleCommand? command))
                {
                    try
                    {
                        command.Execute();
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Помилка виконання команди: {ex.Message}\n");
                    }
                }
                else
                {
                    Console.WriteLine($"Невідома команда '{input}'. Введіть 'help' для перегляду списку команд.\n");
                }
            }
        }

        private static void PrintCommands(Dictionary<string, IConsoleCommand> commands)
        {
            Console.WriteLine("\nДоступні команди:");
            foreach (var pair in commands)
            {
                Console.WriteLine($"  {pair.Key,-14} - {pair.Value.GetDescription()}");
            }
            Console.WriteLine("  help           - показати список команд");
            Console.WriteLine("  exit           - вийти з програми\n");
        }
    }
}