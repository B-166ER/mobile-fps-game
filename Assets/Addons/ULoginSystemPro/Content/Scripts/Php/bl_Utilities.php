<?php
/*
ULogin Pro - Utility Functions
Version: 2.5.0
Description: Common validation and utility functions used across the ULogin system
*/

class ULoginUtilities
{
    private $connection;

    public function __construct($connection = null)
    {
        $this->connection = $connection;
    }

    // ===========================================
    // VALIDATION FUNCTIONS
    // ===========================================

    /**
     * Validates email format using PHP's built-in filter
     * 
     * @param string $email The email to validate
     * @return bool True if email is valid
     */
    public function isValidEmail(string $email): bool
    {
        return filter_var($email, FILTER_VALIDATE_EMAIL) !== false;
    }

    /**
     * Validates password strength
     * Minimum 6 characters, at least one letter and one number
     * 
     * @param string $password The password to validate
     * @return bool True if password meets requirements
     */
    public function isValidPassword(string $password): bool
    {
        return strlen($password) >= 6 &&
            preg_match('/[A-Za-z]/', $password) &&
            preg_match('/[0-9]/', $password);
    }

    /**
     * Validates username format
     * 3-20 characters, alphanumeric plus underscore, dot, hyphen
     * 
     * @param string $username The username to validate
     * @return bool True if username is valid
     */
    public function isValidUsername(string $username): bool
    {
        return preg_match('/^[a-zA-Z0-9._-]{3,20}$/', $username) === 1;
    }

    /**
     * Validates nickname format
     * 3-30 characters, allow more characters including spaces
     * 
     * @param string $nickname The nickname to validate
     * @return bool True if nickname is valid
     */
    public function isValidNickname(string $nickname): bool
    {
        return preg_match('/^[a-zA-Z0-9\s._-]{3,30}$/', $nickname) === 1;
    }

    /**
     * Validates IP address format (IPv4 and IPv6)
     * 
     * @param string $ip The IP address to validate
     * @return bool True if IP is valid
     */
    public function isValidIP(string $ip): bool
    {
        return filter_var($ip, FILTER_VALIDATE_IP) !== false;
    }

    /**
     * Validates device ID format
     * 1-128 characters, alphanumeric plus underscore and hyphen
     * 
     * @param string $deviceId Device ID to validate
     * @return bool True if device ID is valid
     */
    public function isValidDeviceId(string $deviceId): bool
    {
        return preg_match('/^[a-zA-Z0-9_-]{1,128}$/', $deviceId) === 1;
    }

    /**
     * Validates Photon ID format
     * 1-64 characters, alphanumeric plus underscore and hyphen
     * 
     * @param string $photonId Photon ID to validate
     * @return bool True if Photon ID is valid
     */
    public function isValidPhotonId(string $photonId): bool
    {
        return preg_match('/^[a-zA-Z0-9_-]{1,64}$/', $photonId) === 1;
    }

    /**
     * Validates user ID format (numeric and positive)
     * 
     * @param string $userId User ID to validate
     * @return bool True if user ID is valid
     */
    public function isValidUserId(string $userId): bool
    {
        return is_numeric($userId) && (int)$userId > 0;
    }

    /**
     * Validates database name format
     * Alphanumeric plus underscore, 1-64 characters
     * 
     * @param string $dbName Database name to validate
     * @return bool True if database name is valid
     */
    public function isValidDatabaseName(string $dbName): bool
    {
        return preg_match('/^[a-zA-Z0-9_]{1,64}$/', $dbName) === 1;
    }

    /**
     * Validates operation type (numeric within valid range)
     * 
     * @param int $type Operation type to validate
     * @return bool True if operation type is valid
     */
    public function isValidOperationType(int $type): bool
    {
        return $type >= 1 && $type <= 10; // Adjust range as needed
    }

    /**
     * Validates directory path format
     * 
     * @param string $path Directory path to validate
     * @return bool True if path is valid
     */
    public function isValidDirectoryPath(string $path): bool
    {
        // Basic validation to prevent directory traversal
        return !preg_match('/\.\.\/|\.\.\\\\/', $path) &&
            preg_match('/^[a-zA-Z0-9\/_-]+$/', $path);
    }

    /**
     * Validates session ID format
     * 
     * @param string $sessionId Session ID to validate
     * @return bool True if session ID is valid
     */
    public function isValidSessionId(string $sessionId): bool
    {
        return preg_match('/^[a-zA-Z0-9]{20,128}$/', $sessionId) === 1;
    }

    /**
     * Validates top limit parameter for rankings
     * 
     * @param mixed $topParam The top parameter to validate
     * @return int Valid top limit (between 1 and 100)
     */
    public function validateTopLimit($topParam): int
    {
        $top = (int)$topParam;
        return max(1, min(100, $top)); // Clamp between 1 and 100
    }

    // ===========================================
    // SANITIZATION FUNCTIONS
    // ===========================================

    /**
     * Sanitizes input from GET parameters
     * 
     * @param string $key The GET parameter key
     * @param bool $required Whether the parameter is required
     * @param string|null $sessionId Optional session ID for decryption
     * @return string|null The sanitized value or null if not set
     * @throws InvalidArgumentException if required parameter is missing
     */
    public function sanitizeGetInput(string $key, bool $required = false, ?string $sessionId = null): ?string
    {
        $value = $_GET[$key] ?? null;

        if ($required && ($value === null || $value === '')) {
            throw new InvalidArgumentException("Required parameter '{$key}' is missing");
        }

        return $value !== null ? Utils::sanitaze_var($value, $this->connection, $sessionId) : null;
    }

    /**
     * Sanitizes input from POST parameters
     * 
     * @param string $key The POST parameter key
     * @param bool $required Whether the parameter is required
     * @param string|null $sessionId Optional session ID for decryption
     * @return string|null The sanitized value or null if not set
     * @throws InvalidArgumentException if required parameter is missing
     */
    public function sanitizePostInput(string $key, bool $required = false, ?string $sessionId = null): ?string
    {
        $value = $_POST[$key] ?? null;

        if ($required && ($value === null || $value === '')) {
            throw new InvalidArgumentException("Required parameter '{$key}' is missing");
        }

        return $value !== null ? Utils::sanitaze_var($value, $this->connection, $sessionId) : null;
    }

    /**
     * Sanitizes output data for display
     * 
     * @param string $data The data to sanitize
     * @return string The sanitized data
     */
    public function sanitizeOutput(string $data): string
    {
        return htmlspecialchars($data, ENT_QUOTES, 'UTF-8');
    }

    /**
     * Sanitizes content for email or display purposes
     * 
     * @param string $content The content to sanitize
     * @return string The sanitized content
     */
    public function sanitizeContent(string $content): string
    {
        // Remove potentially dangerous HTML tags while preserving basic formatting
        $allowedTags = '<p><br><strong><em><u>';
        return strip_tags($content, $allowedTags);
    }

    // ===========================================
    // SESSION AND SECURITY FUNCTIONS
    // ===========================================

    /**
     * Validates session from POST data
     * 
     * @return string|null The validated session ID or null if not set
     */
    public function validateSession(): ?string
    {
        $sid = $_POST['sid'] ?? null;
        if ($sid !== null) {
            Utils::check_session($sid);
            return Utils::sanitaze_var($sid, $this->connection);
        }
        return null;
    }

    /**
     * Validates security hash for authentication
     * 
     * @param string $data The data used to generate the hash
     * @param string $providedHash The hash provided by the client
     * @return bool True if hash is valid
     */
    public function validateSecurityHash(string $data, string $providedHash): bool
    {
        $expectedHash = Utils::get_secret_hash($data);
        return hash_equals($expectedHash, $providedHash);
    }

    /**
     * Validates Photon authentication key
     * 
     * @param string $providedKey Key provided in request
     * @return bool True if key is valid
     */
    public function validatePhotonKey(string $providedKey): bool
    {
        return hash_equals(PHOTON_KEY, $providedKey);
    }

    /**
     * Validates authentication parameters for login
     * 
     * @param array $params Associative array of parameters to validate
     * @throws InvalidArgumentException if required parameters are missing or invalid
     */
    public function validateAuthParameters(array $params): void
    {
        if (empty($params['name'])) {
            http_response_code(400);
            throw new InvalidArgumentException('Username is required');
        }

        if (empty($params['password'])) {
            http_response_code(400);
            throw new InvalidArgumentException('Password is required');
        }

        // Validate username format (alphanumeric and common special characters)
        if (!preg_match('/^[a-zA-Z0-9_.-]+$/', $params['name'])) {
            http_response_code(400);
            throw new InvalidArgumentException('Invalid username format');
        }
    }

    // ===========================================
    // UTILITY FUNCTIONS
    // ===========================================

    /**
     * Checks if demo mode is enabled and prevents destructive operations
     * 
     * @return bool True if operation should be blocked
     */
    public function isDemoModeBlocked(): bool
    {
        if (DEMO_MODE) {
            echo "This is a demo server, this operation can't be executed.";
            return true;
        }
        return false;
    }

    /**
     * Validates password security against common patterns
     * 
     * @param string $password Password to validate
     * @param string $username Username to check against
     * @param string $authApp Authentication app identifier
     * @return bool True if password meets security requirements
     */
    public function validatePasswordSecurity(string $password, string $username, string $authApp): bool
    {
        // Check minimum requirements
        if (!$this->isValidPassword($password)) {
            return false;
        }

        // Check if password contains username (case insensitive)
        if (stripos($password, $username) !== false) {
            return false;
        }

        // Check against common weak passwords
        $weakPasswords = ['123456', 'password', 'qwerty', '12345678', 'abc123'];
        if (in_array(strtolower($password), $weakPasswords)) {
            return false;
        }

        return true;
    }

    /**
     * Generates a secure random token
     * 
     * @param int $length Token length (default: 32)
     * @return string The generated token
     */
    public function generateSecureToken(int $length = 32): string
    {
        try {
            return bin2hex(random_bytes($length / 2));
        } catch (Exception $e) {
            // Fallback to less secure method if random_bytes fails
            return substr(str_shuffle('0123456789abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ'), 0, $length);
        }
    }

    /**
     * Validates SQL parameter names to prevent injection
     * 
     * @param string $sql The SQL parameter to validate
     * @return bool True if parameter is safe
     */
    public function validateSqlParameter(string $sql): bool
    {
        try {
            // Check for dangerous SQL characters
            $dangerous_chars = ['=', ';', '--', '/*', '*/', 'union', 'select', 'insert', 'update', 'delete', 'drop'];

            $sql_lower = strtolower($sql);
            foreach ($dangerous_chars as $char) {
                if (strpos($sql_lower, $char) !== false) {
                    return false;
                }
            }

            // Additional validation for field names (alphanumeric, underscore only)
            return preg_match('/^[a-zA-Z_][a-zA-Z0-9_]*$/', $sql) === 1;
        } catch (Exception $e) {
            error_log("validateSqlParameter error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Checks rate limiting based on IP address
     * Basic implementation - can be extended with more sophisticated logic
     * 
     * @param string $ip IP address to check
     * @param int $maxAttempts Maximum attempts allowed
     * @param int $timeWindow Time window in seconds
     * @return bool True if rate limit is exceeded
     */
    public function checkRateLimit(string $ip, int $maxAttempts = 5, int $timeWindow = 300): bool
    {
        $cacheFile = __DIR__ . '/temp/rate_limit_' . md5($ip) . '.txt';

        if (!file_exists(dirname($cacheFile))) {
            mkdir(dirname($cacheFile), 0755, true);
        }

        $attempts = [];
        if (file_exists($cacheFile)) {
            $data = file_get_contents($cacheFile);
            $attempts = $data ? json_decode($data, true) : [];
        }

        $now = time();

        // Remove old attempts outside the time window
        $attempts = array_filter($attempts, function ($timestamp) use ($now, $timeWindow) {
            return ($now - $timestamp) < $timeWindow;
        });

        // Check if limit exceeded
        if (count($attempts) >= $maxAttempts) {
            return true; // Rate limit exceeded
        }

        // Add current attempt
        $attempts[] = $now;
        file_put_contents($cacheFile, json_encode($attempts));

        return false; // Rate limit not exceeded
    }

    /**
     * Cleans up temporary files and resources
     * 
     * @param mysqli_stmt|null $stmt Statement to close
     * @param mysqli|null $link Connection to close
     */
    public function cleanup(?mysqli_stmt $stmt = null, ?mysqli $link = null): void
    {
        try {
            if ($stmt instanceof mysqli_stmt) {
                $stmt->close();
            }
            if ($link instanceof mysqli) {
                // Return connection to pool instead of closing it
                Connection::returnConnection($link);
            }
        } catch (Exception $e) {
            // Ignore cleanup errors
            error_log("Cleanup error: " . $e->getMessage());
        }
    }
}

// Backward compatibility function
function createUtilities($connection = null): ULoginUtilities
{
    return new ULoginUtilities($connection);
}
