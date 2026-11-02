<?php

/**
 * Player Ranking Handler
 * 
 * Provides player ranking data sorted by score in descending order.
 * Returns JSON formatted leaderboard data for the top N players.
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

header('Access-Control-Allow-Origin: *');
header('Content-Type: application/json; charset=utf-8');

require_once "bl_Common.php";
require_once "bl_Functions.php";

/**
 * Player ranking handler class
 */
class RankingHandler
{
    private mysqli $connection;
    private Functions $functions;

    // Default and maximum limits for ranking queries
    private const DEFAULT_TOP_LIMIT = 10;
    private const MAX_TOP_LIMIT = 100;
    private const MIN_TOP_LIMIT = 1;

    /**
     * Constructor initializes database connection
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
    }

    /**
     * Validates and sanitizes the top parameter
     * 
     * @param mixed $topParam The top parameter from POST data
     * @return int The validated top limit
     */
    private function validateTopLimit($topParam): int
    {
        if ($topParam === null || $topParam === '') {
            return self::DEFAULT_TOP_LIMIT;
        }

        $top = filter_var($topParam, FILTER_VALIDATE_INT, [
            'options' => [
                'min_range' => self::MIN_TOP_LIMIT,
                'max_range' => self::MAX_TOP_LIMIT
            ]
        ]);

        return $top !== false ? $top : self::DEFAULT_TOP_LIMIT;
    }

    /**
     * Retrieves player ranking data from database
     * 
     * @param int $limit Number of top players to retrieve
     * @return array Array of player data
     * @throws RuntimeException if database query fails
     */
    private function getPlayerRankings(int $limit): array
    {
        $sql = "SELECT name, nick, kills, deaths, score, status, clan 
                FROM " . PLAYERS_DB . " 
                WHERE active = '1' 
                ORDER BY score DESC, kills DESC 
                LIMIT ?";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Database prepare error: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('i', $limit);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Database execute error: ' . mysqli_error($this->connection));
        }

        $result = $stmt->get_result();
        $players = [];

        while ($row = $result->fetch_assoc()) {
            $players[] = [
                'name' => $this->sanitizeOutput($row['name']),
                'nick' => $this->sanitizeOutput($row['nick']),
                'kills' => (int)$row['kills'],
                'deaths' => (int)$row['deaths'],
                'score' => (int)$row['score'],
                'status' => $this->sanitizeOutput($row['status']),
                'clan' => $this->sanitizeOutput($row['clan']),
                'kdr' => $this->calculateKDR((int)$row['kills'], (int)$row['deaths'])
            ];
        }

        $stmt->close();
        return $players;
    }

    /**
     * Calculates kill-to-death ratio
     * 
     * @param int $kills Number of kills
     * @param int $deaths Number of deaths
     * @return float The calculated KDR
     */
    private function calculateKDR(int $kills, int $deaths): float
    {
        if ($deaths === 0) {
            return (float)$kills;
        }
        return round($kills / $deaths, 2);
    }

    /**
     * Sanitizes output data to prevent XSS
     * 
     * @param mixed $value The value to sanitize
     * @return string The sanitized value
     */
    private function sanitizeOutput($value): string
    {
        return htmlspecialchars((string)$value, ENT_QUOTES, 'UTF-8');
    }

    /**
     * Generates the ranking response
     * 
     * @return void
     */
    public function generateRanking(): void
    {
        try {
            $topLimit = $this->validateTopLimit($_POST['top'] ?? null);
            $players = $this->getPlayerRankings($topLimit);

            if (empty($players)) {
                http_response_code(204); // No Content
                echo json_encode(['message' => 'No players found'], JSON_THROW_ON_ERROR);
                return;
            }

            $response = [
                'success' => true,
                'total' => count($players),
                'limit' => $topLimit,
                'players' => $players,
                'generated_at' => date('c') // ISO 8601 format
            ];

            echo json_encode($response, JSON_THROW_ON_ERROR | JSON_PRETTY_PRINT);
        } catch (JsonException $e) {
            error_log("JSON encoding error in ranking: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Failed to encode response'], JSON_THROW_ON_ERROR);
        } catch (Exception $e) {
            error_log("Ranking error: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Internal server error'], JSON_THROW_ON_ERROR);
        }
    }

    /**
     * Cleanup resources
     */
    public function __destruct()
    {
        $this->functions->cleanup(null, $this->connection);
    }
}

// Execute ranking generation
try {
    $rankingHandler = new RankingHandler();
    $rankingHandler->generateRanking();
} catch (Exception $e) {
    error_log("Fatal ranking error: " . $e->getMessage());
    http_response_code(500);
    echo json_encode(['error' => 'Service unavailable'], JSON_THROW_ON_ERROR);
}

exit();
