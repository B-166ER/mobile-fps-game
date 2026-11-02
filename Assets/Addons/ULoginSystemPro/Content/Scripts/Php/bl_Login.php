<?php

/**
 * User Login Handler
 * 
 * Handles user authentication for the Unity game cloud system.
 * Supports both standard password authentication and custom app authentication.
 * Returns user data in either pipe-delimited format or JSON format.
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Functions.php";
require_once "bl_Utilities.php";

/**
 * Login handler class for user authentication
 */
class LoginHandler
{
    private mysqli $connection;
    private Functions $functions;
    private ULoginUtilities $utilities;
    private ?string $sessionId;

    /**
     * Constructor initializes database connection and session validation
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
     * @return string The sanitized value or empty string if not set
     */
    private function sanitizeInput(string $key): string
    {
        $value = $_POST[$key] ?? '';
        return Utils::sanitaze_var($value, $this->connection, $this->sessionId);
    }

    /**
     * Validates required authentication parameters
     * 
     * @param array $params Associative array of parameters to validate
     * @throws InvalidArgumentException if required parameters are missing or invalid
     */
    private function validateAuthParameters(array $params): void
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

    /**
     * Retrieves user data from database by username
     * 
     * @param string $username The username to search for
     * @return array|null User data array or null if not found
     * @throws RuntimeException if database query fails
     */
    private function getUserByName(string $username): ?array
    {
        $sql = "SELECT * FROM " . PLAYERS_DB . " WHERE name = ?";
        $stmt = $this->connection->prepare($sql);

        if (!$stmt) {
            throw new RuntimeException('Database prepare error: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('s', $username);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Database execute error: ' . mysqli_error($this->connection));
        }

        $stmt->store_result();

        if ($stmt->num_rows === 0) {
            $stmt->close();
            return null;
        }

        $result = $this->functions->fetchAssocStatement($stmt);
        $stmt->close();

        return $result;
    }

    /**
     * Validates password against security policies
     * 
     * @param string $password The password to validate
     * @param string $username The username for additional validation
     * @param string $authApp The authentication app identifier
     * @return bool True if password passes validation
     */
    private function validatePasswordSecurity(string $password, string $username, string $authApp): bool
    {
        // Prevent authentication for accounts with reversed password matching username
        if ($authApp === "ulogin") {
            $reversedPassword = strrev($password);
            if ($reversedPassword === $username) {
                return false;
            }
        }

        return true;
    }

    /**
     * Checks if user account is active
     * 
     * @param array $userData User data from database
     * @param string $authApp Authentication app identifier
     * @return bool True if account is active
     */
    private function isAccountActive(array $userData, string $authApp): bool
    {
        return $userData['active'] == "1" || $authApp !== "ulogin";
    }

    /**
     * Main authentication process
     * 
     * @return void
     */
    public function authenticate(): void
    {
        try {
            // Sanitize input parameters
            $username = $this->sanitizeInput('name');
            $password = $this->sanitizeInput('password');
            $authApp = $this->sanitizeInput('appAuth') ?: 'ulogin';
            $jsonResponse = isset($_POST['json']);

            // Validate parameters
            $this->validateAuthParameters([
                'name' => $username,
                'password' => $password
            ]);

            // Get user data
            $userData = $this->getUserByName($username);

            if ($userData === null) {
                http_response_code(401);
                return;
            }

            // Verify password
            if (!password_verify($password, $userData['password'])) {
                http_response_code(401);
                return;
            }

            // Additional password security validation
            if (!$this->validatePasswordSecurity($password, $username, $authApp)) {
                http_response_code(401);
                return;
            }

            // Check account status
            if (!$this->isAccountActive($userData, $authApp)) {
                echo "007"; // Account not active error code
                return;
            }

            // Return user data in requested format
            if ($jsonResponse) {
                $this->returnDataJson($userData);
            } else {
                $this->printData($userData);
            }
        } catch (Exception $e) {
            error_log("Login error: " . $e->getMessage());
            http_response_code(500);
        }
    }

    /**
     * Returns user data in pipe-delimited format
     * 
     * @param array $userData User data from database
     * @return void
     */
    private function printData(array $userData): void
    {
        $data = "success\n";

        foreach ($userData as $key => $value) {
            // Exclude sensitive data from response
            if ($key === "password") {
                continue;
            }
            $data .= $key . "|" . $value . "\n";
        }

        if (PER_TO_PER_ENCRYPTION && $this->sessionId !== null) {
            $data = "encrypt" . Utils::encrypt_aes($data, $this->sessionId);
        }

        echo $data;
    }

    /**
     * Returns user data in JSON format
     * 
     * @param array $userData User data from database
     * @return void
     */
    private function returnDataJson(array $userData): void
    {
        $responseData = [];

        foreach ($userData as $key => $value) {
            // Exclude sensitive data from response
            if ($key === "password") {
                continue;
            }
            $responseData[$key] = $value;
        }

        $json = json_encode($responseData, JSON_THROW_ON_ERROR);

        if (PER_TO_PER_ENCRYPTION && $this->sessionId !== null) {
            $json = "encrypt" . Utils::encrypt_aes($json, $this->sessionId);
        }

        echo $json;
    }

    /**
     * Cleanup resources
     */
    public function __destruct()
    {
        $this->functions->cleanup(null, $this->connection);
    }
}

// Execute authentication
try {
    $loginHandler = new LoginHandler();
    $loginHandler->authenticate();
} catch (Exception $e) {
    error_log("Fatal login error: " . $e->getMessage());
    http_response_code(500);
}

exit();
