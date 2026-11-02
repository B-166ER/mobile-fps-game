<?php

/**
 * Email Handler Class
 * 
 * Provides comprehensive email functionality including:
 * - SMTP and native mail support
 * - Template-based email generation
 * - Secure email sending with validation
 * - Configuration-based setup
 * - HTML and plain text support
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once 'bl_Common.php';
require __DIR__ . '/vendor/autoload.php';

use PHPMailer\PHPMailer\PHPMailer;
use PHPMailer\PHPMailer\SMTP;
use PHPMailer\PHPMailer\Exception as PHPMailerException;

/**
 * Enhanced mail creator class with modern PHP practices
 */
class MailCreator
{
    private const DEFAULT_CHARSET = 'UTF-8';
    private const EMAIL_TIMEOUT = 30;

    private array $config;

    /**
     * Constructor with optional configuration
     * 
     * @param array $config Email configuration override
     */
    public function __construct(array $config = [])
    {
        $this->config = $this->mergeDefaultConfig($config);
    }

    /**
     * Merges user config with defaults
     * 
     * @param array $config User configuration
     * @return array Merged configuration
     */
    private function mergeDefaultConfig(array $config): array
    {
        $defaults = [
            'is_smtp' => IS_SMTP,
            'host' => SMTP_HOST,
            'username' => SMTP_USER,
            'password' => SMTP_PASSWORD,
            'port' => SMTP_PORT,
            'use_tls' => USE_TLS,
            'charset' => self::DEFAULT_CHARSET,
            'timeout' => self::EMAIL_TIMEOUT,
            'game_name' => GAME_NAME ?? 'ULogin Pro',
            'debug' => false
        ];

        return array_merge($defaults, $config);
    }

    /**
     * Validates email address
     * 
     * @param string $email Email to validate
     * @return bool True if email is valid
     */
    private function isValidEmail(string $email): bool
    {
        return filter_var($email, FILTER_VALIDATE_EMAIL) !== false;
    }

    /**
     * Sanitizes email content
     * 
     * @param string $content Content to sanitize
     * @return string Sanitized content
     */
    private function sanitizeContent(string $content): string
    {
        return htmlspecialchars($content, ENT_QUOTES, 'UTF-8');
    }

    /**
     * Sends email using SMTP
     * 
     * @param string $from Sender email
     * @param string $to Recipient email
     * @param string $subject Email subject
     * @param string $message Email message
     * @return bool True if sent successfully
     * @throws RuntimeException if SMTP configuration is invalid
     */
    private function sendViaSMTP(string $from, string $to, string $subject, string $message): bool
    {
        $mail = new PHPMailer(true);

        try {
            // Validate required SMTP configuration
            if (empty($this->config['host']) || empty($this->config['username']) || empty($this->config['password'])) {
                throw new RuntimeException('SMTP configuration is incomplete');
            }

            // Server settings
            $mail->isSMTP();
            $mail->SMTPAuth = true;
            $mail->CharSet = $this->config['charset'];
            $mail->Host = $this->config['host'];
            $mail->Port = (int)$this->config['port'];
            $mail->Timeout = $this->config['timeout'];

            // Security settings
            if ($this->config['use_tls']) {
                $mail->SMTPSecure = PHPMailer::ENCRYPTION_STARTTLS;
            } else {
                $mail->SMTPSecure = PHPMailer::ENCRYPTION_SMTPS;
            }

            // Authentication
            $mail->Username = $this->config['username'];
            $mail->Password = $this->config['password'];

            // Content settings
            $mail->isHTML(true);

            // Sender and recipient
            $mail->setFrom($from, $this->config['game_name']);
            $mail->addAddress($to);
            $mail->addReplyTo($from, $this->config['game_name']);

            // Email content
            $mail->Subject = $this->sanitizeContent($subject);
            $mail->Body = $message;
            $mail->AltBody = strip_tags($message);

            // Debug settings
            if ($this->config['debug']) {
                $mail->SMTPDebug = SMTP::DEBUG_SERVER;
                $mail->Debugoutput = function ($str, $level) {
                    error_log("PHPMailer Debug [{$level}]: {$str}");
                };
            }

            return $mail->send();
        } catch (PHPMailerException $e) {
            error_log("SMTP Email error: " . $e->getMessage());
            return false;
        } catch (Exception $e) {
            error_log("Email sending error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Sends email using native PHP mail function
     * 
     * @param string $from Sender email
     * @param string $to Recipient email
     * @param string $subject Email subject
     * @param string $message Email message
     * @return bool True if sent successfully
     */
    private function sendViaNativeMail(string $from, string $to, string $subject, string $message): bool
    {
        try {
            $headers = [
                "From: {$from}",
                "Reply-To: {$from}",
                "MIME-Version: 1.0",
                "Content-Type: text/html; charset={$this->config['charset']}",
                "X-Mailer: ULogin Pro Mailer"
            ];

            $headersString = implode("\r\n", $headers);

            return mail(
                $to,
                $this->sanitizeContent($subject),
                $message,
                $headersString
            );
        } catch (Exception $e) {
            error_log("Native mail error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Main send method that chooses between SMTP and native mail
     * 
     * @param string $from Sender email address
     * @param string $to Recipient email address
     * @param string $subject Email subject
     * @param string $message Email message (HTML supported)
     * @return bool True if email sent successfully
     * @throws InvalidArgumentException if email addresses are invalid
     */
    public function Send(string $from, string $to, string $subject, string $message): bool
    {
        // Validate input parameters
        if (!$this->isValidEmail($from)) {
            throw new InvalidArgumentException("Invalid sender email address: {$from}");
        }

        if (!$this->isValidEmail($to)) {
            throw new InvalidArgumentException("Invalid recipient email address: {$to}");
        }

        if (empty($subject)) {
            throw new InvalidArgumentException("Email subject cannot be empty");
        }

        if (empty($message)) {
            throw new InvalidArgumentException("Email message cannot be empty");
        }

        try {
            if ($this->config['is_smtp']) {
                return $this->sendViaSMTP($from, $to, $subject, $message);
            } else {
                return $this->sendViaNativeMail($from, $to, $subject, $message);
            }
        } catch (Exception $e) {
            error_log("Mail sending failed: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Sends email with template support
     * 
     * @param string $from Sender email
     * @param string $to Recipient email
     * @param string $subject Email subject
     * @param string $templatePath Path to HTML template
     * @param array $variables Variables to replace in template
     * @return bool True if sent successfully
     */
    public function sendWithTemplate(string $from, string $to, string $subject, string $templatePath, array $variables = []): bool
    {
        try {
            if (!file_exists($templatePath) || !is_readable($templatePath)) {
                throw new RuntimeException("Template file not found or not readable: {$templatePath}");
            }

            $template = file_get_contents($templatePath);
            if ($template === false) {
                throw new RuntimeException("Failed to read template file: {$templatePath}");
            }

            // Replace variables in template
            foreach ($variables as $key => $value) {
                $placeholder = '{' . strtoupper($key) . '}';
                $template = str_replace($placeholder, $this->sanitizeContent((string)$value), $template);
            }

            return $this->Send($from, $to, $subject, $template);
        } catch (Exception $e) {
            error_log("Template email error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Tests email configuration
     * 
     * @return bool True if configuration is working
     */
    public function testConfiguration(): bool
    {
        if (!$this->config['is_smtp']) {
            // For native mail, just check if mail function exists
            return function_exists('mail');
        }

        try {
            $mail = new PHPMailer(true);
            $mail->isSMTP();
            $mail->Host = $this->config['host'];
            $mail->Port = (int)$this->config['port'];
            $mail->SMTPAuth = true;
            $mail->Username = $this->config['username'];
            $mail->Password = $this->config['password'];

            if ($this->config['use_tls']) {
                $mail->SMTPSecure = PHPMailer::ENCRYPTION_STARTTLS;
            } else {
                $mail->SMTPSecure = PHPMailer::ENCRYPTION_SMTPS;
            }

            $result = $mail->smtpConnect();
            $mail->smtpClose();

            return $result;
        } catch (Exception $e) {
            error_log("SMTP configuration test failed: " . $e->getMessage());
            return false;
        }
    }
}
