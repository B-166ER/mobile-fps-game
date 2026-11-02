<?php

/**
 * Account Activation Handler
 * 
 * Handles user account activation through email verification codes including:
 * - Activation code validation
 * - Account status verification
 * - Template-based response generation
 * - Secure activation processing
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Functions.php";

/**
 * Account activation handler class
 */
class ActivationHandler
{
    private mysqli $connection;
    private Functions $functions;

    // Template files
    private const TEMPLATE_ACCOUNT_CREATED = 'templates/account-created.htm';
    private const TEMPLATE_ACCOUNT_ALREADY_CREATED = 'templates/account-already-created.htm';

    // Activation statuses
    private const STATUS_INACTIVE = 0;
    private const STATUS_ACTIVE = 1;
    private const VERIFY_COMPLETED = 'done';

    /**
     * Constructor initializes database connection
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
    }

    /**
     * Validates activation code format
     * 
     * @param string $code Activation code to validate
     * @return bool True if code format is valid
     */
    private function isValidActivationCode(string $code): bool
    {
        // Activation code should be alphanumeric and reasonable length
        return preg_match('/^[a-zA-Z0-9]{20,128}$/', $code) === 1;
    }

    /**
     * Loads template file content
     * 
     * @param string $templatePath Path to template file
     * @return string Template content
     * @throws RuntimeException if template cannot be loaded
     */
    private function loadTemplate(string $templatePath): string
    {
        if (!file_exists($templatePath) || !is_readable($templatePath)) {
            throw new RuntimeException("Template file not found or not readable: {$templatePath}");
        }

        $content = file_get_contents($templatePath);
        if ($content === false) {
            throw new RuntimeException("Failed to read template file: {$templatePath}");
        }

        return $content;
    }

    /**
     * Checks if user exists with given activation code
     * 
     * @param string $code Activation code
     * @return array|null User data if found, null otherwise
     * @throws RuntimeException if database query fails
     */
    private function getUserByActivationCode(string $code): ?array
    {
        $sql = "SELECT id, name, email, active, verify 
                FROM " . PLAYERS_DB . " 
                WHERE verify = ?";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare user lookup query: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param('s', $code);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Failed to execute user lookup query: ' . mysqli_error($this->connection));
        }

        $result = $stmt->get_result();
        $userData = $result->fetch_assoc();
        $stmt->close();

        return $userData ?: null;
    }

    /**
     * Activates user account
     * 
     * @param string $code Activation code
     * @return bool True if activation successful
     * @throws RuntimeException if database query fails
     */
    private function activateUserAccount(string $code): bool
    {
        $sql = "UPDATE " . PLAYERS_DB . " 
                SET active = ?, verify = ? 
                WHERE verify = ? AND active = ?";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare activation update query: ' . mysqli_error($this->connection));
        }

        $activeStatus = self::STATUS_ACTIVE;
        $verifyStatus = self::VERIFY_COMPLETED;
        $inactiveStatus = self::STATUS_INACTIVE;

        $stmt->bind_param('issi', $activeStatus, $verifyStatus, $code, $inactiveStatus);

        if (!$stmt->execute()) {
            $stmt->close();
            throw new RuntimeException('Failed to execute activation update query: ' . mysqli_error($this->connection));
        }

        $rowsAffected = $stmt->affected_rows;
        $stmt->close();

        return $rowsAffected > 0;
    }

    /**
     * Logs activation attempt
     * 
     * @param string $code Activation code
     * @param bool $success Whether activation was successful
     * @param string $result Result description
     * @return void
     */
    private function logActivationAttempt(string $code, bool $success, string $result): void
    {
        try {
            $status = $success ? 'SUCCESS' : 'FAILED';
            $ip = $_SERVER['REMOTE_ADDR'] ?? 'unknown';
            $userAgent = $_SERVER['HTTP_USER_AGENT'] ?? 'unknown';

            error_log("Activation [{$status}]: Code={$code}, Result={$result}, IP={$ip}, UA={$userAgent}");
        } catch (Exception $e) {
            // Ignore logging errors
        }
    }

    /**
     * Processes account activation request
     * 
     * @param string $code Activation code from GET parameter
     * @return void
     */
    public function processActivation(string $code): void
    {
        try {
            // Validate activation code format
            if (!$this->isValidActivationCode($code)) {
                $this->logActivationAttempt($code, false, 'Invalid code format');
                echo 'Invalid activation code format.';
                return;
            }

            // Check if user exists with this activation code
            $userData = $this->getUserByActivationCode($code);

            if (!$userData) {
                $this->logActivationAttempt($code, false, 'Code not found');
                echo 'Invalid activation code: ' . htmlspecialchars($code, ENT_QUOTES, 'UTF-8');
                return;
            }

            // Check if account is already activated
            if ($userData['active'] === self::STATUS_ACTIVE || $userData['verify'] === self::VERIFY_COMPLETED) {
                $this->logActivationAttempt($code, false, 'Already activated');

                try {
                    $template = $this->loadTemplate(self::TEMPLATE_ACCOUNT_ALREADY_CREATED);
                    echo $template;
                } catch (RuntimeException $e) {
                    echo 'Your account has already been activated.';
                }
                return;
            }

            // Activate the account
            if ($this->activateUserAccount($code)) {
                $this->logActivationAttempt($code, true, 'Account activated');

                try {
                    $template = $this->loadTemplate(self::TEMPLATE_ACCOUNT_CREATED);
                    echo $template;
                } catch (RuntimeException $e) {
                    echo 'Your account has been successfully activated!';
                }
            } else {
                $this->logActivationAttempt($code, false, 'Activation failed');
                echo 'Account activation failed. Please try again or contact support.';
            }
        } catch (Exception $e) {
            error_log("Activation processing error: " . $e->getMessage());
            $this->logActivationAttempt($code, false, 'Internal error');
            echo 'An error occurred during activation. Please try again later.';
        }
    }

    /**
     * Main method to handle activation requests
     * 
     * @return void
     */
    public function handleRequest(): void
    {
        try {
            // Get and sanitize activation code
            $code = $_GET['code'] ?? '';

            if (empty($code)) {
                echo 'Activation code is required.';
                return;
            }

            // Sanitize the activation code
            $sanitizedCode = Utils::sanitaze_var($code, $this->connection);

            if (empty($sanitizedCode)) {
                echo 'Invalid activation code.';
                return;
            }

            // Process the activation
            $this->processActivation($sanitizedCode);
        } catch (Exception $e) {
            error_log("Activation handler error: " . $e->getMessage());
            echo 'Service temporarily unavailable. Please try again later.';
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

// Execute activation request
try {
    $activationHandler = new ActivationHandler();
    $activationHandler->handleRequest();
} catch (Exception $e) {
    error_log("Fatal activation error: " . $e->getMessage());
    echo 'Service unavailable';
}

exit();
