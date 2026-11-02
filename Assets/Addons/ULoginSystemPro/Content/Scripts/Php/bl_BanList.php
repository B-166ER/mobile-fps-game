<?php

/**
 * Ban List Handler
 * 
 * Handles ban checking and verification operations including:
 * - IP-based ban checking
 * - Device ID ban checking
 * - User ban verification
 * - Comprehensive ban status queries
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Functions.php";
require_once "bl_Utilities.php";

/**
 * Ban list handler class
 */
class BanListHandler
{
    private mysqli $connection;
    private Functions $functions;
    private ULoginUtilities $utilities;

    // Operation types
    private const OP_BAN_CHECK_IP_DEVICE = 2;
    private const OP_BAN_VERIFICATION = 3;
    private const OP_BAN_CHECK_EXTENDED = 4;

    /**
     * Constructor initializes database connection
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
        $this->utilities = new ULoginUtilities($this->connection);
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
        $value = $_POST[$key] ?? null;

        if ($required && ($value === null || $value === '')) {
            throw new InvalidArgumentException("Required parameter '{$key}' is missing");
        }

        return $value !== null ? Utils::sanitaze_var($value, $this->connection) : null;
    }

    /**
     * Checks for bans by IP or Device ID
     * 
     * @param string $ip IP address to check
     * @param string $deviceId Device ID to check
     * @return array|null Ban data if found, null otherwise
     * @throws RuntimeException if database query fails
     */
    private function checkBanByIpOrDevice(string $ip, string $deviceId): ?array
    {
        $sql = "SELECT user_id, name, reason, ip, device_id, `by`, date 
                FROM " . BANS_DB . " 
                WHERE ip = ? OR device_id = ? 
                ORDER BY date DESC 
                LIMIT 1";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare ban check query: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('ss', $ip, $deviceId);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Failed to execute ban check query: ' . mysqli_error($this->connection));
        }

        $result = $stmt->get_result();
        $banData = $result->fetch_assoc();
        $stmt->close();

        return $banData ?: null;
    }

    /**
     * Comprehensive ban verification by IP, username, or device ID
     * 
     * @param string $ip IP address to check
     * @param string $username Username to check
     * @param string $deviceId Device ID to check
     * @return bool True if any ban is found
     * @throws RuntimeException if database query fails
     */
    private function verifyBanStatus(string $ip, string $username, string $deviceId): bool
    {
        $sql = "SELECT 1 FROM " . BANS_DB . " 
                WHERE ip = ? OR name = ? OR device_id = ? 
                LIMIT 1";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare ban verification query: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('sss', $ip, $username, $deviceId);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Failed to execute ban verification query: ' . mysqli_error($this->connection));
        }

        $stmt->store_result();
        $hasBan = $stmt->num_rows > 0;
        $stmt->close();

        return $hasBan;
    }

    /**
     * Handles ban check operations (types 2 and 4)
     * 
     * @param string $ip IP address
     * @param string $deviceId Device ID
     * @return void
     */
    private function handleBanCheck(string $ip, string $deviceId): void
    {
        try {
            $banData = $this->checkBanByIpOrDevice($ip, $deviceId);

            if ($banData) {
                // Sanitize output data
                foreach ($banData as $key => $value) {
                    if (is_string($value)) {
                        $banData[$key] = htmlspecialchars($value, ENT_QUOTES, 'UTF-8');
                    }
                }

                http_response_code(202); // Accepted - ban found
                echo json_encode($banData, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
            } else {
                http_response_code(204); // No Content - no ban found
            }
        } catch (JsonException $e) {
            error_log("JSON encoding error in ban check: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Failed to encode response'], JSON_THROW_ON_ERROR);
        } catch (Exception $e) {
            error_log("Ban check error: " . $e->getMessage());
            http_response_code(500);
            echo json_encode(['error' => 'Internal server error'], JSON_THROW_ON_ERROR);
        }
    }

    /**
     * Handles ban verification operation (type 3)
     * 
     * @param string $ip IP address
     * @param string $username Username
     * @param string $deviceId Device ID
     * @return void
     */
    private function handleBanVerification(string $ip, string $username, string $deviceId): void
    {
        try {
            $isBanned = $this->verifyBanStatus($ip, $username, $deviceId);

            if ($isBanned) {
                http_response_code(202); // Accepted - ban found
            } else {
                http_response_code(204); // No Content - no ban found
            }
        } catch (Exception $e) {
            error_log("Ban verification error: " . $e->getMessage());
            http_response_code(500);
        }
    }

    /**
     * Main method to handle ban list operations
     * 
     * @return void
     */
    public function handleRequest(): void
    {
        try {
            // Sanitize input parameters
            $deviceId = $this->sanitizeInput('deviceId', true);
            $ip = $this->sanitizeInput('ip') ?? '';
            $username = $this->sanitizeInput('name') ?? '';
            $operationType = (int)($this->sanitizeInput('typ') ?? 0);

            // Validate IP if provided
            if (!empty($ip) && !$this->utilities->isValidIP($ip)) {
                http_response_code(400);
                echo 'Invalid IP address format.';
                return;
            }

            // Validate username if provided
            if (!empty($username) && !$this->utilities->isValidUsername($username)) {
                http_response_code(400);
                echo 'Invalid username format.';
                return;
            }

            // Route to appropriate operation
            switch ($operationType) {
                case self::OP_BAN_CHECK_IP_DEVICE:
                case self::OP_BAN_CHECK_EXTENDED:
                    if (empty($ip)) {
                        http_response_code(400);
                        echo 'IP address is required for ban check operations.';
                        return;
                    }
                    $this->handleBanCheck($ip, $deviceId);
                    break;

                case self::OP_BAN_VERIFICATION:
                    if (empty($ip) || empty($username)) {
                        http_response_code(400);
                        echo 'IP address and username are required for ban verification.';
                        return;
                    }
                    $this->handleBanVerification($ip, $username, $deviceId);
                    break;

                default:
                    http_response_code(400);
                    echo 'Invalid request type.';
                    break;
            }
        } catch (InvalidArgumentException $e) {
            http_response_code(400);
            echo 'Invalid request: ' . $e->getMessage();
        } catch (Exception $e) {
            error_log("Ban list handler error: " . $e->getMessage());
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

// Execute ban list operation
try {
    $banListHandler = new BanListHandler();
    $banListHandler->handleRequest();
} catch (Exception $e) {
    error_log("Fatal ban list error: " . $e->getMessage());
    http_response_code(500);
    echo 'Service unavailable';
}

exit();
