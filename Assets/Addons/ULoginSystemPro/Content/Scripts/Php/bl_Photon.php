<?php

/**
 * Photon Server Integration Handler
 * 
 * Manages communication with Photon game servers including:
 * - User authentication with Photon
 * - Ban checking integration
 * - Secure parameter validation
 * - Custom authentication key verification
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

header('Access-Control-Allow-Origin: *');
header('Content-Type: application/json; charset=UTF-8');

require_once 'bl_Common.php';
require_once 'bl_Functions.php';

// Change this with the parameter you set in the Photon Dashboard!
const PHOTON_KEY = 'CUSTOM_KEY_HERE';

/**
 * Photon server integration handler
 */
class PhotonHandler
{
    private mysqli $connection;
    private Functions $functions;

    // Photon operation types
    private const TYPE_AUTHENTICATION = 0;

    // Photon response codes
    private const RESULT_SUCCESS = 1;
    private const RESULT_FAILED = 2;
    private const RESULT_ERROR = 3;

    /**
     * Constructor initializes database connection
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
    }

    /**
     * Sanitizes and validates input parameters
     * 
     * @param string $key The GET parameter key
     * @param bool $required Whether the parameter is required
     * @return string|null The sanitized value or null if not set
     * @throws InvalidArgumentException if required parameter is missing
     */
    private function sanitizeInput(string $key, bool $required = false): ?string
    {
        $value = $_GET[$key] ?? null;

        if ($required && ($value === null || $value === '')) {
            throw new InvalidArgumentException("Required parameter '{$key}' is missing");
        }

        return $value !== null ? Utils::sanitaze_var($value, $this->connection) : null;
    }

    /**
     * Validates Photon authentication key
     * 
     * @param string $providedKey Key provided in request
     * @return bool True if key is valid
     */
    private function validatePhotonKey(string $providedKey): bool
    {
        return hash_equals(PHOTON_KEY, $providedKey);
    }

    /**
     * Validates user ID format
     * 
     * @param string $userId User ID to validate
     * @return bool True if user ID is valid
     */
    private function isValidUserId(string $userId): bool
    {
        return is_numeric($userId) && (int)$userId > 0;
    }

    /**
     * Validates IP address format
     * 
     * @param string $ip IP address to validate
     * @return bool True if IP is valid
     */
    private function isValidIP(string $ip): bool
    {
        return filter_var($ip, FILTER_VALIDATE_IP) !== false;
    }

    /**
     * Validates device ID format
     * 
     * @param string $deviceId Device ID to validate
     * @return bool True if device ID is valid
     */
    private function isValidDeviceId(string $deviceId): bool
    {
        return preg_match('/^[a-zA-Z0-9_-]{1,128}$/', $deviceId) === 1;
    }

    /**
     * Validates Photon ID format
     * 
     * @param string $photonId Photon ID to validate
     * @return bool True if Photon ID is valid
     */
    private function isValidPhotonId(string $photonId): bool
    {
        return preg_match('/^[a-zA-Z0-9_-]{1,64}$/', $photonId) === 1;
    }

    /**
     * Checks if user is banned by various criteria
     * 
     * @param int $userId User ID
     * @param string $ip IP address
     * @param string $deviceId Device ID
     * @return array|null Ban data if found, null otherwise
     * @throws RuntimeException if database query fails
     */
    private function checkUserBan(int $userId, string $ip, string $deviceId): ?array
    {
        $sql = "SELECT user_id, name, reason, ip, device_id, `by`, ban_date 
                FROM " . BANS_DB . " 
                WHERE user_id = ? OR ip = ? OR device_id = ? 
                ORDER BY ban_date DESC 
                LIMIT 1";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare ban check query: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('iss', $userId, $ip, $deviceId);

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
     * Logs authentication attempt
     * 
     * @param int $userId User ID
     * @param string $ip IP address
     * @param string $photonId Photon ID
     * @param bool $success Whether authentication was successful
     * @return void
     */
    private function logAuthenticationAttempt(int $userId, string $ip, string $photonId, bool $success): void
    {
        try {
            $status = $success ? 'success' : 'failed';
            error_log("Photon auth [{$status}]: User {$userId}, IP {$ip}, Photon ID {$photonId}");
        } catch (Exception $e) {
            // Ignore logging errors
        }
    }

    /**
     * Sends JSON response to Photon
     * 
     * @param int $resultCode Response code
     * @param string $message Response message
     * @param array $data Additional data
     * @return void
     */
    private function setResult(int $resultCode, string $message, array $data = []): void
    {
        try {
            $response = [
                'ResultCode' => $resultCode,
                'Message' => htmlspecialchars($message, ENT_QUOTES, 'UTF-8')
            ];

            // Add additional data if provided
            if (!empty($data)) {
                $response = array_merge($response, $data);
            }

            echo json_encode($response, JSON_THROW_ON_ERROR | JSON_UNESCAPED_UNICODE);
        } catch (JsonException $e) {
            error_log("Photon JSON encoding error: " . $e->getMessage());
            echo json_encode([
                'ResultCode' => self::RESULT_ERROR,
                'Message' => 'Internal server error'
            ]);
        }
    }

    /**
     * Handles user authentication for Photon
     * 
     * @param int $userId User ID
     * @param string $ip User IP address
     * @param string $deviceId User device ID
     * @param string $photonId Photon ID
     * @return void
     */
    private function handleAuthentication(int $userId, string $ip, string $deviceId, string $photonId): void
    {
        try {
            // Check if the player is banned
            $banData = $this->checkUserBan($userId, $ip, $deviceId);

            if ($banData) {
                $this->logAuthenticationAttempt($userId, $ip, $photonId, false);

                // Sanitize ban reason for output
                $reason = htmlspecialchars($banData['reason'] ?? 'Banned', ENT_QUOTES, 'UTF-8');
                $this->setResult(self::RESULT_ERROR, "You are banned. Reason: {$reason}");
                return;
            }

            // Log successful authentication
            $this->logAuthenticationAttempt($userId, $ip, $photonId, true);

            // Return successful authentication response
            $this->setResult(self::RESULT_SUCCESS, 'Authentication successful', [
                'UserId' => $photonId
            ]);
        } catch (Exception $e) {
            error_log("Photon authentication error: " . $e->getMessage());
            $this->logAuthenticationAttempt($userId, $ip, $photonId, false);
            $this->setResult(self::RESULT_ERROR, 'Internal authentication error');
        }
    }

    /**
     * Main method to handle Photon requests
     * 
     * @return void
     */
    public function handleRequest(): void
    {
        try {
            // Sanitize and validate input parameters
            $type = $this->sanitizeInput('type', true);
            $photonId = $this->sanitizeInput('photonId', true);
            $userId = $this->sanitizeInput('userId', true);
            $userIp = $this->sanitizeInput('ip', true);
            $userDeviceId = $this->sanitizeInput('deviceId', true);
            $photonKey = $this->sanitizeInput('photonKey', true);

            // Validate Photon authentication key
            if (!$this->validatePhotonKey($photonKey)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid authentication key');
                return;
            }

            // Validate input formats
            if (!is_numeric($type)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid request type format');
                return;
            }

            if (!$this->isValidUserId($userId)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid user ID format');
                return;
            }

            if (!$this->isValidIP($userIp)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid IP address format');
                return;
            }

            if (!$this->isValidDeviceId($userDeviceId)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid device ID format');
                return;
            }

            if (!$this->isValidPhotonId($photonId)) {
                $this->setResult(self::RESULT_ERROR, 'Invalid Photon ID format');
                return;
            }

            $operationType = (int)$type;
            $userIdInt = (int)$userId;

            // Route to appropriate handler based on operation type
            switch ($operationType) {
                case self::TYPE_AUTHENTICATION:
                    $this->handleAuthentication($userIdInt, $userIp, $userDeviceId, $photonId);
                    break;

                default:
                    $this->setResult(self::RESULT_ERROR, "Unsupported operation type: {$operationType}");
                    break;
            }
        } catch (InvalidArgumentException $e) {
            $this->setResult(self::RESULT_ERROR, 'Invalid request parameters: ' . $e->getMessage());
        } catch (Exception $e) {
            error_log("Photon handler error: " . $e->getMessage());
            $this->setResult(self::RESULT_ERROR, 'Internal server error');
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

// Execute Photon request handling
try {
    $photonHandler = new PhotonHandler();
    $photonHandler->handleRequest();
} catch (Exception $e) {
    error_log("Fatal Photon error: " . $e->getMessage());
    echo json_encode([
        'ResultCode' => 3,
        'Message' => 'Service unavailable'
    ]);
}

exit();
