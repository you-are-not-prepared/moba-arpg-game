using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Moba.Online
{
    // Match records on the backend: starting/finishing a match, and the player's history and stats. A game server
    // records its own matches (RecordFromServer); its players prove who they are with a join ticket.
    public static class MatchService
    {
        // Player: a short-lived ticket for joining a game server as this account (null when logged out or offline).
        public static async Task<string> JoinTicket()
        {
            if (!AccountService.IsLoggedIn) return null;
            BackendClient.Response response = await BackendClient.Send("POST", "/me/join-ticket", token: AccountService.SessionToken);
            if (response.Ok) return response.Read<JoinTicketResponse>()?.ticket;
            Debug.LogWarning($"[Matches] No join ticket: {response.ErrorMessage}");
            return null;
        }

        // Game server: the account a player's join ticket belongs to (null if it isn't valid).
        public static async Task<RedeemTicketResponse> RedeemTicket(string ticket, string serverKey)
        {
            BackendClient.Response response = await BackendClient.Send("POST", "/server/join-tickets/redeem",
                JsonUtility.ToJson(new RedeemTicketRequest { ticket = ticket }), serverKey: serverKey);
            if (response.Ok) return response.Read<RedeemTicketResponse>();
            Debug.LogWarning($"[Matches] Join ticket not accepted: {response.ErrorMessage}");
            return null;
        }

        // Game server: the finished match. Returns null on success, otherwise the reason.
        public static async Task<string> RecordFromServer(ServerMatchRequest request, string serverKey)
        {
            BackendClient.Response response = await BackendClient.Send("POST", "/server/matches",
                JsonUtility.ToJson(request), serverKey: serverKey);
            return response.Ok ? null : response.ErrorMessage;
        }

        // Returns the new match's id, or null (logged out, offline, or the server refused).
        public static async Task<string> Start(StartMatchRequest request)
        {
            if (!AccountService.IsLoggedIn) return null;
            BackendClient.Response response =
                await BackendClient.Send("POST", "/matches", JsonUtility.ToJson(request), AccountService.SessionToken);
            if (response.Ok) return response.Read<StartMatchResponse>()?.matchId;
            Debug.LogWarning($"[Matches] Match not recorded: {response.ErrorMessage}");
            return null;
        }

        public static async Task<string> Report(string matchId, MatchResultRequest result)
        {
            BackendClient.Response response = await BackendClient.Send("POST", $"/matches/{matchId}/result",
                JsonUtility.ToJson(result), AccountService.SessionToken);
            return response.Ok ? null : response.ErrorMessage;
        }

        public static async Task<(MatchHistoryResponse history, string error)> History(int limit = 20)
        {
            BackendClient.Response response =
                await BackendClient.Send("GET", $"/me/matches?limit={limit}", token: AccountService.SessionToken);
            return response.Ok ? (response.Read<MatchHistoryResponse>(), null) : (null, response.ErrorMessage);
        }

        // Everything recorded about one match (damage, builds).
        public static async Task<(MatchDetailResponse detail, string error)> Detail(string matchId)
        {
            BackendClient.Response response =
                await BackendClient.Send("GET", $"/me/matches/{matchId}", token: AccountService.SessionToken);
            return response.Ok ? (response.Read<MatchDetailResponse>(), null) : (null, response.ErrorMessage);
        }

        public static async Task<(PlayerStatsResponse stats, string error)> Stats()
        {
            BackendClient.Response response = await BackendClient.Send("GET", "/me/stats", token: AccountService.SessionToken);
            return response.Ok ? (response.Read<PlayerStatsResponse>(), null) : (null, response.ErrorMessage);
        }
    }

    // Wire format (camelCase JSON, read and written with JsonUtility).

    [Serializable]
    public class StartMatchRequest
    {
        public string mode;
        public string mapLayout;
        public List<StartMatchPlayer> players = new();
    }

    [Serializable]
    public class StartMatchPlayer
    {
        public string team;
        public string heroId;
        public bool isBot;
        public bool isLocal;
    }

    [Serializable]
    public class StartMatchResponse
    {
        public string matchId;
    }

    [Serializable]
    public class JoinTicketResponse
    {
        public string ticket;
    }

    [Serializable]
    public class RedeemTicketRequest
    {
        public string ticket;
    }

    [Serializable]
    public class RedeemTicketResponse
    {
        public string accountId;
        public string username;
    }

    // A game server's finished match: the lineup in slot order with everyone's numbers.
    [Serializable]
    public class ServerMatchRequest
    {
        public string mode;
        public string mapLayout;
        public int durationSeconds;
        public string winnerTeam;
        public bool cheatsUsed;
        public List<ServerMatchPlayer> players = new();
        public List<ObjectiveTake> objectives = new();
    }

    [Serializable]
    public class ServerMatchPlayer
    {
        public string team;
        public string heroId;
        public bool isBot;
        // "" for bots and players who weren't logged in.
        public string accountId;
        public int level;
        public int kills;
        public int deaths;
        public int assists;
        public int creepScore;
        public int heroDamage;
        public int totalDamage;
        public int damageTaken;
        public PlayerBuild build;
    }

    [Serializable]
    public class MatchResultRequest
    {
        public string winnerTeam;
        public bool cheatsUsed;
        public List<PlayerResult> players = new();
        public List<ObjectiveTake> objectives = new();
    }

    // A map objective taken (game#51). `objective` is its id ("juggernaut", "shrine_ember", "shard_might"); `slot`
    // the hero who took it, -1 for the whole team.
    [Serializable]
    public class ObjectiveTake
    {
        public string objective;
        public string team;
        public int slot;
        public int atSeconds;
    }

    [Serializable]
    public class PlayerResult
    {
        public int slot;
        public int level;
        public int kills;
        public int deaths;
        public int assists;
        public int creepScore;
        public int heroDamage;
        public int totalDamage;
        public int damageTaken;
        public PlayerBuild build;
    }

    // Final build. Item ids are asset names ("IronBlade", "Spell_Bolt"); "" is an empty slot.
    [Serializable]
    public class PlayerBuild
    {
        public List<string> items = new();
        // Q, W, E, R in order.
        public List<SpellBuild> spells = new();
    }

    [Serializable]
    public class SpellBuild
    {
        public string id;
        public List<string> mods = new();
        // 0 = not learned (or recorded before ranks were).
        public int rank;
    }

    [Serializable]
    public class MatchDetailResponse
    {
        public string matchId;
        public string mode;
        public string mapLayout;
        public int durationSeconds;
        public string winnerTeam;
        public bool won;
        public bool cheatsUsed;
        public int slot;
        public List<MatchDetailPlayer> players = new();
        // Empty for matches recorded before objectives were.
        public List<ObjectiveTake> objectives = new();
    }

    [Serializable]
    public class MatchDetailPlayer
    {
        public int slot;
        public string team;
        public string heroId;
        public bool isBot;
        public string username;
        public int level;
        public int kills;
        public int deaths;
        public int assists;
        public int creepScore;
        // False for matches recorded before damage and builds were tracked.
        public bool hasDetails;
        public int heroDamage;
        public int totalDamage;
        public int damageTaken;
        public PlayerBuild build;
    }

    [Serializable]
    public class MatchHistoryResponse
    {
        public List<MatchSummary> matches = new();
    }

    [Serializable]
    public class MatchSummary
    {
        public string matchId;
        public string mode;
        public string mapLayout;
        public string startedAt;
        public int durationSeconds;
        public string winnerTeam;
        public bool won;
        public bool cheatsUsed;
        public int slot;
        public List<MatchSummaryPlayer> players = new();

        public MatchSummaryPlayer Me => players.Find(p => p.slot == slot);
    }

    [Serializable]
    public class MatchSummaryPlayer
    {
        public int slot;
        public string team;
        public string heroId;
        public bool isBot;
        public string username;
        public int level;
        public int kills;
        public int deaths;
        public int assists;
        public int creepScore;
    }

    [Serializable]
    public class PlayerStatsResponse
    {
        public int matches;
        public int wins;
        public int losses;
        public int kills;
        public int deaths;
        public int assists;
        public int creepScore;
        public List<HeroStats> heroes = new();
    }

    [Serializable]
    public class HeroStats
    {
        public string heroId;
        public int matches;
        public int wins;
    }
}
