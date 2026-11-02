<?php

/**
 * User Registration Handler
 * 
 * Handles user account registration including:
 * - Input validation and sanitization
 * - Username and email uniqueness checks
 * - Password hashing and security
 * - Email verification system
 * - Rate limiting for API requests
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Mailer.php";
require_once "bl_Functions.php";
require_once "bl_Utilities.php";

/**
 * User registration handler class
 */
class RegistrationHandler
{
    private mysqli $connection;
    private Functions $functions;
    private ?string $sessionId;
    private ULoginUtilities $utilities;

    // Registration error codes
    private const ERROR_USER_EXISTS = "003";
    private const ERROR_NICK_EXISTS = "011";
    private const ERROR_EMAIL_EXISTS = "005";
    private const ERROR_EMAIL_NOT_SENT = "006";

    // Default values
    private const DEFAULT_PASSWORD_COST = 12;
    private const DEFAULT_COINS = "0&0"; // Default coin values

    // Rate limiting configuration
    private const RATE_LIMIT_SECONDS = 3;

    /**
     * Constructor initializes database connection and validates session
     */
    public function __construct()
    {
        $this->connection = Connection::dbConnect();
        $this->functions = new Functions($this->connection);
        $this->utilities = new ULoginUtilities($this->connection);
        $this->sessionId = $this->validateSession();

        // Check rate limiting first
        if (!$this->checkRateLimit()) {
            http_response_code(429);
            exit('Rate limit exceeded. Please wait before making another request.');
        }
    }

    /**
     * Validates and retrieves session ID from POST data
     * 
     * @return string|null The sanitized session ID or null if not provided
     */
    private function validateSession(): ?string
    {
        return $this->utilities->validateSession();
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
     * Validates the security hash for registration
     * 
     * @param string $name Username
     * @param string $password Password
     * @param string $providedHash The hash provided by the client
     * @return bool True if hash is valid
     */
    private function validateSecurityHash(string $name, string $password, string $providedHash): bool
    {
        return $this->utilities->validateSecurityHash($name . $password, $providedHash);
    }

    /**
     * Validates coins format
     * 
     * @param string $coins The coins string to validate
     * @return bool True if coins format is valid
     */
    private function isValidCoins(string $coins): bool
    {
        // Coins format: "number&number" (e.g., "100&50")
        return preg_match('/^\d+&\d+$/', $coins) === 1;
    }

    /**
     * Checks username availability
     * 
     * @param string $username Username to check
     * @return bool True if username is available
     */
    private function isUsernameAvailable(string $username): bool
    {
        return !$this->functions->user_exist_custom('name', $username);
    }

    /**
     * Checks nickname availability
     * 
     * @param string $nickname Nickname to check
     * @return bool True if nickname is available
     */
    private function isNicknameAvailable(string $nickname): bool
    {
        return !$this->functions->user_exist_custom('nick', $nickname);
    }

    /**
     * Checks email availability based on multi-email settings
     * 
     * @param string $email Email to check
     * @param bool $allowMultipleEmails Whether multiple emails are allowed
     * @param bool $requireEmailVerification Whether email verification is required
     * @return bool True if email is available/allowed
     */
    private function isEmailAvailable(string $email, bool $allowMultipleEmails, bool $requireEmailVerification): bool
    {
        // If email verification is not required, always allow
        if ($requireEmailVerification) {
            return true;
        }

        // If multiple emails are allowed, don't check uniqueness
        if ($allowMultipleEmails) {
            return true;
        }

        // Check if email already exists
        return !$this->functions->user_exist_custom('email', $email);
    }

    /**
     * Generates a secure verification hash
     * 
     * @return string Random verification hash
     */
    private function generateVerificationHash(): string
    {
        return hash('sha256', uniqid((string)mt_rand(), true) . microtime(true));
    }

    /**
     * Sends verification email to user
     * 
     * @param string $email Recipient email
     * @param string $username Username
     * @param string $verificationHash Verification hash
     * @return bool True if email was sent successfully
     */
    private function sendVerificationEmail(string $email, string $username, string $verificationHash): bool
    {
        try {
            $baseUrl = Utils::get_current_file_url();
            $templatePath = 'templates/email-verification.htm';

            if (!file_exists($templatePath)) {
                error_log("Email template not found: {$templatePath}");
                return false;
            }

            $htmlContent = file_get_contents($templatePath);
            if ($htmlContent === false) {
                error_log("Failed to read email template: {$templatePath}");
                return false;
            }

            // Replace template variables with proper escaping
            $htmlContent = str_replace("#USERNAME#", htmlspecialchars($username, ENT_QUOTES, 'UTF-8'), $htmlContent);
            $htmlContent = str_replace("#BASEURL#", htmlspecialchars($baseUrl, ENT_QUOTES, 'UTF-8'), $htmlContent);
            $htmlContent = str_replace("#HASH#", htmlspecialchars($verificationHash, ENT_QUOTES, 'UTF-8'), $htmlContent);
            $htmlContent = str_replace("#GAMENAME#", htmlspecialchars(GAME_NAME, ENT_QUOTES, 'UTF-8'), $htmlContent);

            $subject = "Activation Code for your " . GAME_NAME . " account";

            $mailer = new MailCreator();
            return $mailer->Send(ADMIN_EMAIL, $email, $subject, $htmlContent);
        } catch (Exception $e) {
            error_log("Failed to send verification email: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Inserts new user into database
     * 
     * @param array $userData User data to insert
     * @return bool True if insertion was successful
     * @throws RuntimeException if database operation fails
     */
    private function insertUser(array $userData): bool
    {
        $sql = "INSERT INTO " . PLAYERS_DB . " (name, nick, password, ip, email, verify, active, coins, purchases, user_date) VALUES (?, ?, ?, ?, ?, ?, ?, ?, '', NOW())";

        $stmt = $this->connection->prepare($sql);
        if (!$stmt) {
            throw new RuntimeException('Failed to prepare user insertion query: ' . mysqli_error($this->connection));
        }

        $stmt->bind_param(
            "ssssssis",
            $userData['name'],
            $userData['nick'],
            $userData['password'],
            $userData['ip'],
            $userData['email'],
            $userData['verify'],
            $userData['active'],
            $userData['coins']
        );

        $result = $stmt->execute();
        $stmt->close();

        if (!$result) {
            throw new RuntimeException('Failed to insert user: ' . mysqli_error($this->connection));
        }

        return true;
    }

    /**
     * Main registration process
     * 
     * @return void
     */
    public function processRegistration(): void
    {
        try {
            // Sanitize and validate input parameters
            $username = $this->sanitizeInput('name', true);
            $nickname = $this->sanitizeInput('nick', true);
            $password = $this->sanitizeInput('password', true);
            $email = $this->sanitizeInput('email') ?? '';
            $userIP = $this->sanitizeInput('uIP', true);
            $hash = $this->sanitizeInput('hash', true);
            $coins = $this->sanitizeInput('coins') ?? self::DEFAULT_COINS;

            // Email and verification settings
            $allowMultipleEmails = ($this->sanitizeInput('multiemail') ?? '1') == '0' ? false : true;
            $requireEmailVerification = ($this->sanitizeInput('emailVerification') ?? '1') == '0' ? false : true;

            // Validate security hash
            if (!$this->validateSecurityHash($username, $password, $hash)) {
                http_response_code(401);
                return;
            }

            // Validate input formats
            if (!$this->utilities->isValidUsername($username)) {
                http_response_code(400);
                echo 'Invalid username format. Username must be 3-20 characters and contain only letters, numbers, dots, underscores, and hyphens.';
                return;
            }

            if (!$this->utilities->isValidNickname($nickname)) {
                http_response_code(400);
                echo 'Invalid nickname format. Nickname must be 3-30 characters.';
                return;
            }

            /* if (!$this->utilities->isValidPassword($password)) {
                http_response_code(400);
                echo 'Password must be at least 6 characters and contain both letters and numbers.';
                return;
            }*/

            if (!$this->utilities->isValidIP($userIP)) {
                http_response_code(400);
                echo 'Invalid IP address format.';
                return;
            }

            if (!empty($email) && $email != 'none' && !$this->utilities->isValidEmail($email)) {
                http_response_code(400);
                echo 'Invalid email address format.';
                return;
            }

            if (!$this->isValidCoins($coins)) {
                http_response_code(400);
                echo 'Invalid coins format.';
                return;
            }

            // Check availability
            if (!$this->isUsernameAvailable($username)) {
                echo self::ERROR_USER_EXISTS;
                return;
            }

            if (!$this->isNicknameAvailable($nickname)) {
                echo self::ERROR_NICK_EXISTS;
                return;
            }

            if (!empty($email) && !$this->isEmailAvailable($email, $allowMultipleEmails, $requireEmailVerification)) {
                echo self::ERROR_EMAIL_EXISTS;
                return;
            }

            // Hash password with secure cost
            $hashedPassword = password_hash($password, PASSWORD_BCRYPT, ['cost' => self::DEFAULT_PASSWORD_COST]);

            // Generate verification hash if email verification is required
            $verificationHash = '';
            $isActive = 1; // Default to active

            if (!$requireEmailVerification && !empty($email)) {
                $verificationHash = $this->generateVerificationHash();
                $isActive = 0; // Require email verification
            }

            // Prepare user data
            $userData = [
                'name' => $username,
                'nick' => $nickname,
                'password' => $hashedPassword,
                'ip' => $userIP,
                'email' => $email,
                'verify' => $verificationHash,
                'active' => $isActive,
                'coins' => $coins
            ];

            // Insert user into database
            $this->insertUser($userData);

            // Send verification email if required
            if (!$requireEmailVerification && !empty($email)) {
                if (!$this->sendVerificationEmail($email, $username, $verificationHash)) {
                    // User was created but email failed - still consider it a partial success
                    error_log("User {$username} registered but verification email failed to send");
                    echo self::ERROR_EMAIL_NOT_SENT;
                    return;
                }
            }

            echo "success";
        } catch (InvalidArgumentException $e) {
            http_response_code(400);
            echo 'Invalid request: ' . $e->getMessage();
        } catch (Exception $e) {
            error_log("Registration error: " . $e->getMessage());
            http_response_code(500);
            echo 'Registration failed. Please try again.';
        }
    }

    /**
     * Rate limiting functionality
     * 
     * @return bool True if request is allowed, false if rate limited
     */
    private function checkRateLimit(): bool
    {
        $clientIP = $this->getClientIP();
        return !$this->utilities->checkRateLimit($clientIP, 1, self::RATE_LIMIT_SECONDS);
    }

    /**
     * Gets client IP address safely
     * 
     * @return string Client IP address
     */
    private function getClientIP(): string
    {
        $headers = [
            'HTTP_CF_CONNECTING_IP',     // Cloudflare
            'HTTP_CLIENT_IP',            // Proxy
            'HTTP_X_FORWARDED_FOR',      // Load balancer/proxy
            'HTTP_X_FORWARDED',          // Proxy
            'HTTP_X_CLUSTER_CLIENT_IP',  // Cluster
            'HTTP_FORWARDED_FOR',        // Proxy
            'HTTP_FORWARDED',            // Proxy
            'REMOTE_ADDR'                // Standard
        ];

        foreach ($headers as $header) {
            if (!empty($_SERVER[$header])) {
                $ip = $_SERVER[$header];

                // Handle comma-separated IPs (X-Forwarded-For can contain multiple IPs)
                if (strpos($ip, ',') !== false) {
                    $ips = array_map('trim', explode(',', $ip));
                    $ip = $ips[0]; // Take the first IP
                }

                if (filter_var($ip, FILTER_VALIDATE_IP) !== false) {
                    return $ip;
                }
            }
        }

        return 'UNKNOWN';
    }

    /**
     * Cleanup resources
     */
    public function __destruct()
    {
        $this->utilities->cleanup(null, $this->connection);
    }
}

// Execute registration
try {
    $registrationHandler = new RegistrationHandler();
    $registrationHandler->processRegistration();
} catch (Exception $e) {
    error_log("Fatal registration error: " . $e->getMessage());
    http_response_code(500);
    echo 'Service unavailable';
}

exit();
