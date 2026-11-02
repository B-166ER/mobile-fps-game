<?php

/**
 * Admin Panel Handler
 * 
 * Handles administrative operations including:
 * - Player banning/unbanning
 * - Player status management
 * - User statistics and listing
 * - Database statistics
 * - Email testing
 * - Account management
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once 'bl_Common.php';
require_once 'bl_Functions.php';
require_once 'bl_Mailer.php';
require_once 'bl_Utilities.php';

/**
 * Admin panel handler class
 */
class AdminHandler
{
    private mysqli $connection;
    private Functions $functions;
    private ?string $sessionId;
    private ULoginUtilities $utilities;

    // Admin operation types
    private const OP_BAN_PLAYER = 1;
    private const OP_UNBAN_PLAYER = 2;
    private const OP_SET_STATUS_BY_NAME = 3;
    private const OP_FETCH_BASIC_STATS = 4;
    private const OP_UPDATE_PLAYER_VALUES = 5;
    private const OP_GET_DATABASE_STATS = 6;
    private const OP_TEST_EMAIL = 7;
    private const OP_SET_STATUS_BY_ID = 8;
    private const OP_GET_USER_LIST = 9;
    private const OP_DELETE_ACCOUNT = 10;

    // Player status constants
    private const STATUS_NORMAL = 0;
    private const STATUS_BANNED = 3;

    // Pagination limits
    private const DEFAULT_PAGE_SIZE = 10;
    private const MAX_PAGE_SIZE = 100;
    private const MIN_PAGE_SIZE = 1;

    /**
     * Constructor initializes database connection and validates session
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
        $this->utilities = new ULoginUtilities($this->connection);
        $this->sessionId = $this->utilities->validateSession();
    }

    /**
     * Sanitizes and validates input parameters
     * 
     * @param string $key The POST parameter key
     * @param bool $required Whether the parameter is required
     * @return string|null The sanitized value or null if not set
     * @throws InvalidArgumentException if required parameter is missing
     */
    private function sanitizeInput(string $key, bool $required = false): ?string
    {
        return $this->utilities->sanitizePostInput($key, $required, $this->sessionId);
    }

    /**
     * Bans a player from the game
     * 
     * @param string $userId User ID to ban
     * @param string $username Username to ban
     * @param string $reason Ban reason
     * @param string|null $ip IP address (optional)
     * @param string $author Admin who issued the ban
     * @param string|null $deviceId Device ID (optional)
     * @return void
     */
    private function banPlayer(string $userId, string $username, string $reason, ?string $ip, string $author, ?string $deviceId): void
    {
        if ($this->utilities->isDemoModeBlocked()) {
            return;
        }

        if (empty($userId) || !is_numeric($userId)) {
            http_response_code(400);
            echo 'Invalid user ID provided.';
            return;
        }

        if (!$this->utilities->isValidUsername($username)) {
            http_response_code(400);
            echo 'Invalid username format.';
            return;
        }

        try {
            // Get IP if not provided
            if (empty($ip)) {
                $stmt = $this->connection->prepare("SELECT ip FROM " . PLAYERS_DB . " WHERE id = ?");
                if (!$stmt) {
                    throw new RuntimeException('Failed to prepare IP query: ' . mysqli_error($this->connection));
                }

                $userIdInt = (int)$userId;
                $stmt->bind_param('i', $userIdInt);
                $stmt->execute();
                $stmt->bind_result($ip);
                $stmt->fetch();
                $stmt->close();

                $ip = $ip ?? 'Unknown';
            }

            // Check if player is already banned
            $stmt = $this->connection->prepare("SELECT 1 FROM " . BANS_DB . " WHERE name = ? OR user_id = ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare ban check query: ' . mysqli_error($this->connection));
            }

            $userIdInt = (int)$userId;
            $stmt->bind_param('si', $username, $userIdInt);
            $stmt->execute();
            $stmt->store_result();

            if ($stmt->num_rows > 0) {
                $stmt->close();
                echo "This player is already banned.";
                return;
            }
            $stmt->close();

            // Insert ban record
            $deviceId = $deviceId ?? '-';
            $stmt = $this->connection->prepare("INSERT INTO " . BANS_DB . " (user_id, name, reason, ip, `by`, device_id) VALUES (?, ?, ?, ?, ?, ?)");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare ban insert query: ' . mysqli_error($this->connection));
            }

            $userIdInt = (int)$userId;
            $stmt->bind_param('isssss', $userIdInt, $username, $reason, $ip, $author, $deviceId);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to insert ban record: ' . mysqli_error($this->connection));
            }
            $stmt->close();

            // Update player status
            $stmt = $this->connection->prepare("UPDATE " . PLAYERS_DB . " SET status = ? WHERE name = ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare status update query: ' . mysqli_error($this->connection));
            }

            $statusBanned = self::STATUS_BANNED;
            $stmt->bind_param('is', $statusBanned, $username);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to update player status: ' . mysqli_error($this->connection));
            }
            $stmt->close();

            echo "success";
        } catch (Exception $e) {
            error_log("Ban player error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to ban player: " . $e->getMessage();
        }
    }

    /**
     * Unbans a player
     * 
     * @param string $username Username to unban
     * @return void
     */
    private function unbanPlayer(string $username): void
    {
        if (!$this->utilities->isValidUsername($username)) {
            http_response_code(400);
            echo 'Invalid username format.';
            return;
        }

        try {
            // Start transaction
            $this->connection->autocommit(false);

            // Delete ban record
            $stmt = $this->connection->prepare("DELETE FROM " . BANS_DB . " WHERE name = ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare ban deletion query: ' . mysqli_error($this->connection));
            }

            $stmt->bind_param('s', $username);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to delete ban record: ' . mysqli_error($this->connection));
            }
            $stmt->close();

            // Update player status
            $stmt = $this->connection->prepare("UPDATE " . PLAYERS_DB . " SET status = ? WHERE name = ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare status update query: ' . mysqli_error($this->connection));
            }

            $statusNormal = self::STATUS_NORMAL;
            $stmt->bind_param('is', $statusNormal, $username);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to update player status: ' . mysqli_error($this->connection));
            }
            $stmt->close();

            // Commit transaction
            $this->connection->commit();
            $this->connection->autocommit(true);

            echo "success";
        } catch (Exception $e) {
            // Rollback transaction
            $this->connection->rollback();
            $this->connection->autocommit(true);

            error_log("Unban player error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to unban player: " . $e->getMessage();
        }
    }

    /**
     * Sets player status
     * 
     * @param string $newStatus New status to set
     * @param string $identifier User identifier (name or ID)
     * @param string $whereField Field to use for WHERE clause ('name' or 'id')
     * @return void
     */
    private function setPlayerStatus(string $newStatus, string $identifier, string $whereField): void
    {
        if ($this->utilities->isDemoModeBlocked()) {
            return;
        }

        // Validate status
        if (!in_array($newStatus, ['0', '1', '2', '3'], true)) {
            http_response_code(400);
            echo 'Invalid status value.';
            return;
        }

        // Validate where field
        if (!in_array($whereField, ['name', 'id'], true)) {
            http_response_code(400);
            echo 'Invalid where field.';
            return;
        }

        try {
            $sql = "UPDATE " . PLAYERS_DB . " SET status = ? WHERE {$whereField} = ?";
            $stmt = $this->connection->prepare($sql);

            if (!$stmt) {
                throw new RuntimeException('Failed to prepare status update query: ' . mysqli_error($this->connection));
            }

            if ($whereField === 'id') {
                $userIdInt = (int)$identifier;
                $stmt->bind_param('si', $newStatus, $userIdInt);
            } else {
                $stmt->bind_param('ss', $newStatus, $identifier);
            }

            if ($stmt->execute()) {
                $stmt->close();
                echo "success";
            } else {
                $stmt->close();
                throw new RuntimeException('Failed to update player status: ' . mysqli_error($this->connection));
            }
        } catch (Exception $e) {
            error_log("Set player status error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to update player status: " . $e->getMessage();
        }
    }

    /**
     * Fetches basic player statistics
     * 
     * @param string $nameOrNick Username or nickname to search for
     * @return void
     */
    private function fetchBasicStats(string $nameOrNick): void
    {
        if (!$this->utilities->isValidUsername($nameOrNick)) {
            http_response_code(400);
            echo 'Invalid username format.';
            return;
        }

        try {
            $userData = $this->functions->get_user_by('name', $nameOrNick);

            if (!$userData) {
                $userData = $this->functions->get_user_by('nick', $nameOrNick);
                if (!$userData) {
                    http_response_code(204);
                    echo "User with this name or nickname does not exist in Database!";
                    return;
                }
            }

            $this->formatBasicStats($userData);
        } catch (Exception $e) {
            error_log("Fetch basic stats error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to fetch user statistics.";
        }
    }

    /**
     * Formats basic player statistics for output
     * 
     * @param array $userData User data array
     * @return void
     */
    private function formatBasicStats(array $userData): void
    {
        // For pipe-delimited format, we need to escape pipe characters but not convert to HTML entities
        $escapeForPipeFormat = function ($value) {
            return str_replace('|', '\\|', (string)$value);
        };

        $stats = sprintf(
            "success|%s|%s|%s|%s|%s|%s|%s|%s|%s|%s|%s",
            $escapeForPipeFormat($userData['name']),
            (int)$userData['kills'],
            (int)$userData['deaths'],
            (int)$userData['score'],
            $escapeForPipeFormat($userData['ip']),
            $escapeForPipeFormat($userData['status']),
            (int)$userData['playtime'],
            $escapeForPipeFormat($userData['nick']),
            (int)$userData['id'],
            $escapeForPipeFormat($userData['coins']),
            $escapeForPipeFormat($userData['user_date'])
        );

        echo $stats;
    }

    /**
     * Updates multiple player values
     * 
     * @param string $userId User ID to update
     * @return void
     */
    private function updatePlayerValues(string $userId): void
    {
        if (!is_numeric($userId)) {
            http_response_code(400);
            echo 'Invalid user ID format.';
            return;
        }

        try {
            // Check if player exists
            if (!$this->functions->user_exist((int)$userId)) {
                http_response_code(404);
                echo "Player {$userId} not found.";
                return;
            }

            $keys = $this->sanitizeInput('keys', true);
            $values = $this->sanitizeInput('values', true);

            $assocArray = $this->functions->string_to_assoc_array($keys, $values, ',');

            if (empty($assocArray)) {
                http_response_code(400);
                echo 'No valid data to update.';
                return;
            }

            // Validate field names to prevent SQL injection
            foreach (array_keys($assocArray) as $field) {
                if (!$this->functions->validate_sql_parameter($field)) {
                    http_response_code(400);
                    echo 'Invalid field name provided.';
                    return;
                }
            }

            // Use safe update method
            if ($this->functions->update_user_data_safe(array_keys($assocArray), array_values($assocArray), 'id', $userId)) {
                echo "done";
            } else {
                throw new RuntimeException('Failed to update player values');
            }
        } catch (Exception $e) {
            error_log("Update player values error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to update player values: " . $e->getMessage();
        }
    }

    /**
     * Gets database statistics
     * 
     * @return void
     */
    private function getDatabaseStats(): void
    {
        try {
            $sql = "
                SELECT
                    (SELECT COUNT(*) FROM " . PLAYERS_DB . ") AS totalPlayers,
                    (SELECT COUNT(*) FROM " . BANS_DB . ") AS totalBans,
                    (SELECT COALESCE(SUM(playtime), 0) FROM " . PLAYERS_DB . ") AS totalPlaytime,
                    (SELECT nick FROM " . PLAYERS_DB . " ORDER BY id DESC LIMIT 1) AS lastPlayerNick
            ";

            $result = $this->connection->query($sql);
            if (!$result) {
                throw new RuntimeException('Database stats query failed: ' . mysqli_error($this->connection));
            }

            $data = $result->fetch_assoc();

            $totalPlayers = (int)($data['totalPlayers'] ?? 0);
            $totalBans = (int)($data['totalBans'] ?? 0);
            $totalPlaytime = (int)($data['totalPlaytime'] ?? 0);
            $lastPlayerNick = str_replace('|', '\\|', $data['lastPlayerNick'] ?? 'N/A');

            echo "success|{$totalPlayers}|{$lastPlayerNick}|{$totalBans}|{$totalPlaytime}";
        } catch (Exception $e) {
            error_log("Get database stats error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to retrieve database statistics.";
        }
    }

    /**
     * Tests email functionality
     * 
     * @param string $email Email address to test
     * @return void
     */
    private function testEmail(string $email): void
    {
        if (!$this->utilities->isValidEmail($email)) {
            http_response_code(400);
            echo 'Invalid email address format.';
            return;
        }

        try {
            $subject = GAME_NAME . " Email Test";
            $htmlContent = "If you receive this email it means that your email server is working correctly.";

            $mailer = new MailCreator();
            if ($mailer->Send(ADMIN_EMAIL, $email, $subject, $htmlContent)) {
                http_response_code(202);
                echo 'Test email sent successfully.';
            } else {
                http_response_code(406);
                echo 'Failed to send test email.';
            }
        } catch (Exception $e) {
            error_log("Test email error: " . $e->getMessage());
            http_response_code(500);
            echo "Email test failed: " . $e->getMessage();
        }
    }

    /**
     * Gets paginated user list
     * 
     * @param int $page Page number
     * @param int $limit Number of users per page
     * @return void
     */
    private function getUserList(int $page, int $limit): void
    {
        // Validate and sanitize pagination parameters
        $page = max(1, $page);
        $limit = max(self::MIN_PAGE_SIZE, min(self::MAX_PAGE_SIZE, $limit));
        $startFrom = ($page - 1) * $limit;

        try {
            // Get users with pagination
            $stmt = $this->connection->prepare("SELECT * FROM " . PLAYERS_DB . " ORDER BY id ASC LIMIT ?, ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare user list query: ' . mysqli_error($this->connection));
            }

            $stmt->bind_param('ii', $startFrom, $limit);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to execute user list query: ' . mysqli_error($this->connection));
            }

            $result = $stmt->get_result();
            $users = [];

            while ($row = $result->fetch_assoc()) {
                // Remove sensitive data - no need for HTML escaping since we're outputting JSON
                unset($row['password']);
                // Convert numeric strings to proper types for cleaner JSON
                foreach ($row as $key => $value) {
                    if (is_numeric($value)) {
                        $row[$key] = is_float($value + 0) ? (float)$value : (int)$value;
                    }
                }
                $users[] = $row;
            }
            $stmt->close();

            if (empty($users)) {
                http_response_code(204);
                echo json_encode(['message' => 'No users found'], JSON_THROW_ON_ERROR);
                return;
            }

            // Get total count
            $result = $this->connection->query("SELECT COUNT(id) AS total_count FROM " . PLAYERS_DB);
            if (!$result) {
                throw new RuntimeException('Failed to get total user count: ' . mysqli_error($this->connection));
            }

            $row = $result->fetch_assoc();
            $totalCount = (int)$row['total_count'];

            $response = [
                'success' => true,
                'users' => $users,
                'total' => $totalCount,
                'page' => $page,
                'limit' => $limit,
                'pages' => ceil($totalCount / $limit)
            ];

            echo json_encode($response, JSON_THROW_ON_ERROR | JSON_PRETTY_PRINT | JSON_UNESCAPED_UNICODE | JSON_UNESCAPED_SLASHES);
        } catch (JsonException $e) {
            error_log("JSON encoding error in user list: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Failed to encode response'], JSON_THROW_ON_ERROR);
        } catch (Exception $e) {
            error_log("Get user list error: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Failed to retrieve user list'], JSON_THROW_ON_ERROR);
        }
    }

    /**
     * Deletes a user account
     * 
     * @param string $userId User ID to delete
     * @return void
     */
    private function deleteAccount(string $userId): void
    {
        if ($this->utilities->isDemoModeBlocked()) {
            return;
        }

        if (!is_numeric($userId) || empty($userId)) {
            http_response_code(400);
            echo "Invalid user ID provided.";
            return;
        }

        try {
            // Check if user exists
            if (!$this->functions->user_exist((int)$userId)) {
                http_response_code(404);
                echo "User not found.";
                return;
            }

            // Start transaction for related data cleanup
            $this->connection->autocommit(false);

            // Delete from bans table if exists
            $stmt = $this->connection->prepare("DELETE FROM " . BANS_DB . " WHERE user_id = ?");
            if ($stmt) {
                $userIdInt = (int)$userId;
                $stmt->bind_param('i', $userIdInt);
                $stmt->execute();
                $stmt->close();
            }

            // Delete user account
            $stmt = $this->connection->prepare("DELETE FROM " . PLAYERS_DB . " WHERE id = ?");
            if (!$stmt) {
                throw new RuntimeException('Failed to prepare account deletion query: ' . mysqli_error($this->connection));
            }

            $userIdInt = (int)$userId;
            $stmt->bind_param('i', $userIdInt);

            if (!$stmt->execute()) {
                $stmt->close();
                throw new RuntimeException('Failed to delete account: ' . mysqli_error($this->connection));
            }
            $stmt->close();

            // Commit transaction
            $this->connection->commit();
            $this->connection->autocommit(true);

            http_response_code(202);
            echo "Account deleted successfully.";
        } catch (Exception $e) {
            // Rollback transaction
            $this->connection->rollback();
            $this->connection->autocommit(true);

            error_log("Delete account error: " . $e->getMessage());
            http_response_code(500);
            echo "Failed to delete account: " . $e->getMessage();
        }
    }

    /**
     * Main method to handle admin operations
     * 
     * @return void
     */
    public function handleOperation(): void
    {
        try {
            // Sanitize input parameters
            $operationType = (int)$this->sanitizeInput('type', true);
            $name = $this->sanitizeInput('name');
            $hash = $this->sanitizeInput('hash', true);

            // Validate security hash
            if (!$this->utilities->validateSecurityHash($name ?? '', $hash)) {
                http_response_code(401);
                return;
            }

            // Route to appropriate operation
            switch ($operationType) {
                case self::OP_BAN_PLAYER:
                    $this->banPlayer(
                        $this->sanitizeInput('userId', true),
                        $name,
                        $this->sanitizeInput('data', true),
                        $this->sanitizeInput('ip'),
                        $this->sanitizeInput('author', true),
                        $this->sanitizeInput('deviceId')
                    );
                    break;

                case self::OP_UNBAN_PLAYER:
                    $this->unbanPlayer($name);
                    break;

                case self::OP_SET_STATUS_BY_NAME:
                    $this->setPlayerStatus($this->sanitizeInput('data', true), $name, 'name');
                    break;

                case self::OP_FETCH_BASIC_STATS:
                    $this->fetchBasicStats($name);
                    break;

                case self::OP_UPDATE_PLAYER_VALUES:
                    $this->updatePlayerValues($name);
                    break;

                case self::OP_GET_DATABASE_STATS:
                    $this->getDatabaseStats();
                    break;

                case self::OP_TEST_EMAIL:
                    $this->testEmail($this->sanitizeInput('data', true));
                    break;

                case self::OP_SET_STATUS_BY_ID:
                    $this->setPlayerStatus($this->sanitizeInput('data', true), $name, 'id');
                    break;

                case self::OP_GET_USER_LIST:
                    $page = (int)($this->sanitizeInput('page') ?? 1);
                    $count = (int)($this->sanitizeInput('count') ?? self::DEFAULT_PAGE_SIZE);
                    $this->getUserList($page, $count);
                    break;

                case self::OP_DELETE_ACCOUNT:
                    $this->deleteAccount($this->sanitizeInput('id', true));
                    break;

                default:
                    http_response_code(400);
                    echo 'Invalid operation type.';
                    break;
            }
        } catch (InvalidArgumentException $e) {
            http_response_code(400);
            echo 'Invalid request: ' . $e->getMessage();
        } catch (Exception $e) {
            error_log("Admin operation error: " . $e->getMessage());
            http_response_code(500);
            echo 'Internal server error';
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

// Execute admin operation
try {
    $adminHandler = new AdminHandler();
    $adminHandler->handleOperation();
} catch (Exception $e) {
    error_log("Fatal admin error: " . $e->getMessage());
    http_response_code(500);
    echo 'Service unavailable';
}

exit();
