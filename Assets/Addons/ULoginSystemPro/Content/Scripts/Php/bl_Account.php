<?php

/**
 * Account Management Handler
 * 
 * Handles various account management operations including:
 * - Password changes
 * - Password reset requests
 * - Nickname changes
 * - Email verification resending
 * - Account deletion
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Functions.php";
require_once "bl_Mailer.php";
require_once 'bl_Utilities.php';

/**
 * Account management handler class
 */
class AccountManager
{
    private mysqli $connection;
    private Functions $functions;
    private ?string $sessionId;
    private ULoginUtilities $utilities;

    // Account operation types
    private const OPERATION_CHANGE_PASSWORD = 1;
    private const OPERATION_RESET_PASSWORD_EMAIL = 2;
    private const OPERATION_RESET_PASSWORD = 3;
    private const OPERATION_CHANGE_NICKNAME = 4;
    private const OPERATION_RESEND_VERIFICATION = 5;
    private const OPERATION_DELETE_ACCOUNT = 6;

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
     * @return string The sanitized value or empty string if not set
     */
    private function sanitizeInput(string $key): string
    {
        $value = $_POST[$key] ?? '';
        return Utils::sanitaze_var($value, $this->connection, $this->sessionId);
    }

    /**
     * Changes user password with current password verification
     * 
     * @param string $userId User ID
     * @param string $currentPassword Current password for verification
     * @param string $newPassword New password to set
     * @return void
     */
    private function changePassword(string $userId, string $currentPassword, string $newPassword): void
    {
        if (!$this->functions->user_exist((int)$userId)) {
            http_response_code(404);
            echo "008"; // User not found
            return;
        }

        if (!$this->utilities->isValidPassword($newPassword)) {
            http_response_code(406);
            echo "Invalid password format";
            return;
        }

        $userData = $this->functions->get_user_by('id', $userId);
        if (!$userData || !password_verify($currentPassword, $userData['password'])) {
            http_response_code(401);
            echo "002"; // Wrong password
            return;
        }

        $hashedPassword = password_hash($newPassword, PASSWORD_BCRYPT, ['cost' => 12]);

        if ($this->functions->update_user_row_safe('password', $hashedPassword, 'id', $userId)) {
            success_response();
        } else {
            fail_response();
        }
    }

    /**
     * Sends password reset email confirmation
     * 
     * @param string $username Username
     * @param string $email Email address
     * @param string $resetCode Reset code to include in email
     * @return void
     */
    private function sendPasswordResetEmail(string $username, string $email, string $resetCode): void
    {
        if (!$this->utilities->isValidEmail($email)) {
            http_response_code(400);
            echo "004"; // Invalid email
            return;
        }

        $userData = $this->functions->get_user_by('name', $username);
        if (!$userData || $userData['email'] !== $email) {
            http_response_code(404);
            echo "009"; // User or email not found or not matching
            return;
        }

        $subject = "Reset password request";
        $htmlContent = file_get_contents('templates/reset-password-confirmation.htm');

        if ($htmlContent === false) {
            http_response_code(500);
            echo "Template file not found";
            return;
        }

        $htmlContent = str_replace("#USERNAME#", htmlspecialchars($username, ENT_QUOTES, 'UTF-8'), $htmlContent);
        $htmlContent = str_replace("#CODE#", htmlspecialchars($resetCode, ENT_QUOTES, 'UTF-8'), $htmlContent);

        $mailer = new MailCreator();
        if ($mailer->Send(ADMIN_EMAIL, $email, $subject, $htmlContent)) {
            echo "success";
        } else {
            http_response_code(500);
            echo "006"; // Email not sent
        }
    }

    /**
     * Resets user password without current password verification
     * 
     * @param string $username Username
     * @param string $newPassword New password to set
     * @return void
     */
    private function resetPassword(string $username, string $newPassword): void
    {
        if (!$this->utilities->isValidPassword($newPassword)) {
            http_response_code(400);
            echo "Invalid password format";
            return;
        }

        $userData = $this->functions->get_user_by('name', $username);
        if (!$userData) {
            http_response_code(404);
            echo "008"; // User not found
            return;
        }

        $hashedPassword = password_hash($newPassword, PASSWORD_BCRYPT, ['cost' => 12]);

        if ($this->functions->update_user_row_safe('password', $hashedPassword, 'name', $username)) {
            echo "success";
        } else {
            http_response_code(500);
            echo "Failed to update password";
        }
    }

    /**
     * Changes user nickname
     * 
     * @param string $userId User ID
     * @param string $newNickname New nickname to set
     * @return void
     */
    private function changeNickname(string $userId, string $newNickname): void
    {
        if (!$this->utilities->isValidNickname($newNickname)) {
            http_response_code(400);
            echo "Invalid nickname format";
            return;
        }

        // Check if nickname already exists
        if ($this->functions->user_exist_custom('nick', $newNickname)) {
            http_response_code(409);
            echo "008"; // Nickname already exists
            return;
        }

        if ($this->functions->update_user_row_safe('nick', $newNickname, 'name', $userId)) {
            echo "success";
        } else {
            http_response_code(500);
            echo "Failed to update nickname";
        }
    }

    /**
     * Resends verification email
     * 
     * @param string $email Email address
     * @return void
     */
    private function resendVerificationEmail(string $email): void
    {
        if (!$this->utilities->isValidEmail($email)) {
            http_response_code(400);
            echo "004"; // Invalid email
            return;
        }

        $userData = $this->functions->get_user_by('email', $email);
        if (!$userData) {
            http_response_code(204);
            return;
        }

        $baseUrl = Utils::get_current_file_url();
        $verificationHash = $userData['verify'];

        $htmlContent = file_get_contents('templates/email-verification.htm');
        if ($htmlContent === false) {
            http_response_code(500);
            echo "Template file not found";
            return;
        }

        $htmlContent = str_replace("#USERNAME#", htmlspecialchars($userData['name'], ENT_QUOTES, 'UTF-8'), $htmlContent);
        $htmlContent = str_replace("#BASEURL#", htmlspecialchars($baseUrl, ENT_QUOTES, 'UTF-8'), $htmlContent);
        $htmlContent = str_replace("#HASH#", htmlspecialchars($verificationHash, ENT_QUOTES, 'UTF-8'), $htmlContent);
        $htmlContent = str_replace("#GAMENAME#", htmlspecialchars(GAME_NAME, ENT_QUOTES, 'UTF-8'), $htmlContent);

        $subject = "Activation Code for your " . GAME_NAME . " account";

        $mailer = new MailCreator();
        if ($mailer->Send(ADMIN_EMAIL, $email, $subject, $htmlContent)) {
            http_response_code(202);
        } else {
            http_response_code(206);
        }
    }

    /**
     * Deletes user account
     * 
     * @param string $userId User ID
     * @param string $confirmationName Username for confirmation
     * @return void
     */
    private function deleteAccount(string $userId, string $confirmationName): void
    {
        $userData = $this->functions->get_user_by('id', $userId);
        if (!$userData || $userData['name'] !== $confirmationName) {
            http_response_code(405);
            return;
        }

        $sql = "DELETE FROM " . PLAYERS_DB . " WHERE id = ?";
        $stmt = $this->connection->prepare($sql);

        if (!$stmt) {
            http_response_code(500);
            error_log("Database prepare error: " . mysqli_error($this->connection));
            return;
        }

        $stmt->bind_param('i', $userId);

        if ($stmt->execute()) {
            $stmt->close();
            http_response_code(202);
        } else {
            $stmt->close();
            http_response_code(500);
            error_log("Failed to delete account: " . mysqli_error($this->connection));
        }
    }

    /**
     * Main method to handle account operations
     * 
     * @return void
     */
    public function handleOperation(): void
    {
        try {
            // Sanitize input parameters
            $userId = $this->sanitizeInput('id');
            $operationType = (int)$this->sanitizeInput('type');
            $password = $this->sanitizeInput('password');
            $data = $this->sanitizeInput('data');
            $email = $this->sanitizeInput('email');
            $hash = $this->sanitizeInput('hash');

            // Validate security hash
            if (!$this->utilities->validateSecurityHash($userId, $hash)) {
                http_response_code(401);
                return;
            }

            // Route to appropriate operation
            switch ($operationType) {
                case self::OPERATION_CHANGE_PASSWORD:
                    $this->changePassword($userId, $password, $data);
                    break;

                case self::OPERATION_RESET_PASSWORD_EMAIL:
                    $this->sendPasswordResetEmail($userId, $email, $data);
                    break;

                case self::OPERATION_RESET_PASSWORD:
                    $this->resetPassword($userId, $password);
                    break;

                case self::OPERATION_CHANGE_NICKNAME:
                    $this->changeNickname($userId, $data);
                    break;

                case self::OPERATION_RESEND_VERIFICATION:
                    $this->resendVerificationEmail($email);
                    break;

                case self::OPERATION_DELETE_ACCOUNT:
                    $this->deleteAccount($userId, $data);
                    break;

                default:
                    http_response_code(400);
                    echo "Invalid operation type";
                    break;
            }
        } catch (Exception $e) {
            error_log("Account operation error: " . $e->getMessage());
            http_response_code(500);
            echo "An error occurred while processing your request";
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

// Execute account operation
try {
    $accountManager = new AccountManager();
    $accountManager->handleOperation();
} catch (Exception $e) {
    error_log("Fatal account management error: " . $e->getMessage());
    http_response_code(500);
}

exit();
