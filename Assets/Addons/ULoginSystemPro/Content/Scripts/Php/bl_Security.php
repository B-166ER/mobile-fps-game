<?php

/**
 * Security and Encryption Handler
 * 
 * Provides comprehensive security functionality including:
 * - RSA key pair generation and management
 * - AES encryption/decryption for client communication
 * - Static and dynamic key management
 * - Session-based encryption support
 * - Secure communication protocols
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

require_once "bl_Common.php";
require_once "bl_Functions.php";
require __DIR__ . '/vendor/autoload.php';

use phpseclib\Crypt\RSA;

/**
 * Security and encryption handler class
 */
class SecurityHandler
{
    // Encryption constants
    private const KEY_LENGTH = 2048;
    private const AES_INDICATOR = 'seae#';
    private const AES_METHOD = 'aes-256-cbc';
    private const STATIC_KEYS = false; // True for static keys, false for dynamic keys

    // Key storage paths
    private const KEYS_DIR = 'keys';
    private const PUBLIC_KEY_FILE = 'keys/public.pem';
    private const PRIVATE_KEY_FILE = 'keys/private.pem';

    // Session key names
    private const SESSION_PUBLIC_KEY = 'rsapublickey';
    private const SESSION_PRIVATE_KEY = 'rsaprivatekey';

    private Functions $functions;

    /**
     * Constructor
     */
    public function __construct()
    {
        if (function_exists('mysqli_connect')) {
            $connection = Connection::dbConnect();
            $this->functions = new Functions($connection);
        }
    }

    /**
     * Validates if directory path is safe
     * 
     * @param string $path Directory path to validate
     * @return bool True if path is safe
     */
    private function isValidDirectoryPath(string $path): bool
    {
        $realPath = realpath($path);
        if ($realPath === false) {
            return false;
        }

        $basePath = realpath(__DIR__);
        return strpos($realPath, $basePath) === 0;
    }

    /**
     * Validates session ID format
     * 
     * @param string $sessionId Session ID to validate
     * @return bool True if session ID is valid
     */
    private function isValidSessionId(string $sessionId): bool
    {
        return preg_match('/^[a-zA-Z0-9]{26,40}$/', $sessionId) === 1;
    }

    /**
     * Creates secure directory for key storage
     * 
     * @return bool True if directory created or exists
     * @throws RuntimeException if directory creation fails
     */
    private function createSecureKeysDirectory(): bool
    {
        try {
            if (is_dir(self::KEYS_DIR)) {
                return true;
            }

            if (!mkdir(self::KEYS_DIR, 0600, true)) {
                throw new RuntimeException('Failed to create keys directory');
            }

            return true;
        } catch (Exception $e) {
            error_log("Key directory creation error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Generates static RSA key pair and saves to files
     * 
     * @return bool True if keys generated successfully
     * @throws RuntimeException if key generation fails
     */
    private function generateStaticKeys(): bool
    {
        try {
            if (file_exists(self::PUBLIC_KEY_FILE)) {
                return true;
            }

            if (!$this->createSecureKeysDirectory()) {
                throw new RuntimeException('Cannot create secure keys directory');
            }

            $rsa = new RSA();
            $rsa->setPrivateKeyFormat(RSA::PRIVATE_FORMAT_XML);
            $rsa->setPublicKeyFormat(RSA::PUBLIC_FORMAT_XML);

            $keys = $rsa->createKey(self::KEY_LENGTH);
            if (!$keys || !isset($keys['privatekey']) || !isset($keys['publickey'])) {
                throw new RuntimeException('Failed to generate RSA key pair');
            }

            $privateKey = $keys['privatekey'];
            $publicKey = $keys['publickey'];

            // Save keys with secure permissions
            if (file_put_contents(self::PRIVATE_KEY_FILE, $privateKey) === false) {
                throw new RuntimeException('Failed to save private key');
            }

            if (file_put_contents(self::PUBLIC_KEY_FILE, $publicKey) === false) {
                throw new RuntimeException('Failed to save public key');
            }

            // Set secure permissions
            chmod(self::PRIVATE_KEY_FILE, 0600);
            chmod(self::PUBLIC_KEY_FILE, 0644);

            return true;
        } catch (Exception $e) {
            error_log("Static key generation error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Generates RSA key pair (static or dynamic based on configuration)
     * 
     * @return string|null Public key or null on failure
     * @throws RuntimeException if key generation fails
     */
    public function generateKeyPair(): ?string
    {
        try {
            if (self::STATIC_KEYS) {
                if (!$this->generateStaticKeys()) {
                    throw new RuntimeException('Failed to generate static keys');
                }

                $publicKey = file_get_contents(self::PUBLIC_KEY_FILE);
                if ($publicKey === false) {
                    throw new RuntimeException('Failed to read static public key');
                }

                return $publicKey;
            } else {
                // Dynamic keys using session storage
                if (!isset($_SESSION[self::SESSION_PUBLIC_KEY])) {
                    $rsa = new RSA();
                    $rsa->setPrivateKeyFormat(RSA::PRIVATE_FORMAT_XML);
                    $rsa->setPublicKeyFormat(RSA::PUBLIC_FORMAT_XML);

                    $keys = $rsa->createKey(self::KEY_LENGTH);
                    if (!$keys || !isset($keys['privatekey']) || !isset($keys['publickey'])) {
                        throw new RuntimeException('Failed to generate dynamic RSA key pair');
                    }

                    $_SESSION[self::SESSION_PRIVATE_KEY] = $keys['privatekey'];
                    $_SESSION[self::SESSION_PUBLIC_KEY] = $keys['publickey'];
                }

                return $_SESSION[self::SESSION_PUBLIC_KEY];
            }
        } catch (Exception $e) {
            error_log("Key pair generation error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Encrypts text using RSA public key
     * 
     * @param string $clearText Text to encrypt
     * @return string|null Encrypted text or null on failure
     * @throws RuntimeException if encryption fails
     */
    public function encrypt(string $clearText): ?string
    {
        try {
            if (empty($clearText)) {
                throw new InvalidArgumentException('Clear text cannot be empty');
            }

            $rsa = new RSA();
            $rsa->setEncryptionMode(RSA::ENCRYPTION_PKCS1);
            $rsa->setPublicKeyFormat(RSA::PUBLIC_FORMAT_XML);

            if (self::STATIC_KEYS) {
                if (!file_exists(self::PUBLIC_KEY_FILE)) {
                    throw new RuntimeException('Static public key file not found');
                }

                $publicKey = file_get_contents(self::PUBLIC_KEY_FILE);
                if ($publicKey === false) {
                    throw new RuntimeException('Failed to read static public key');
                }

                $rsa->loadKey($publicKey);
            } else {
                if (!isset($_SESSION[self::SESSION_PUBLIC_KEY])) {
                    throw new RuntimeException('Dynamic public key not found in session');
                }

                $rsa->loadKey($_SESSION[self::SESSION_PUBLIC_KEY]);
            }

            $encryptedBytes = $rsa->encrypt($clearText);
            if ($encryptedBytes === false) {
                throw new RuntimeException('RSA encryption failed');
            }

            return rawurlencode(base64_encode($encryptedBytes));
        } catch (Exception $e) {
            error_log("Encryption error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Decrypts text using RSA private key or AES
     * 
     * @param string $encrypted Encrypted text
     * @return string|null Decrypted text or null on failure
     * @throws RuntimeException if decryption fails
     */
    public function decrypt(string $encrypted): ?string
    {
        try {
            if (empty($encrypted)) {
                return '';
            }

            // Check if this is AES encrypted data
            if (strlen($encrypted) > 5 && substr($encrypted, 0, strlen(self::AES_INDICATOR)) === self::AES_INDICATOR) {
                $aesEncrypted = substr($encrypted, strlen(self::AES_INDICATOR));
                return $this->aesDecryptFromClient($aesEncrypted);
            }

            // RSA decryption
            $rsa = new RSA();
            $rsa->setEncryptionMode(RSA::ENCRYPTION_PKCS1);
            $rsa->setPrivateKeyFormat(RSA::PRIVATE_FORMAT_XML);

            if (self::STATIC_KEYS) {
                if (!file_exists(self::PRIVATE_KEY_FILE)) {
                    throw new RuntimeException('Static private key file not found');
                }

                $privateKey = file_get_contents(self::PRIVATE_KEY_FILE);
                if ($privateKey === false) {
                    throw new RuntimeException('Failed to read static private key');
                }

                $rsa->loadKey($privateKey);
            } else {
                if (!isset($_SESSION[self::SESSION_PRIVATE_KEY])) {
                    throw new RuntimeException('Dynamic private key not found in session');
                }

                $rsa->loadKey($_SESSION[self::SESSION_PRIVATE_KEY]);
            }

            $encryptedBytes = base64_decode(rawurldecode($encrypted));
            if ($encryptedBytes === false) {
                throw new RuntimeException('Failed to decode encrypted data');
            }

            $clearText = $rsa->decrypt($encryptedBytes);
            if ($clearText === false) {
                throw new RuntimeException('RSA decryption failed');
            }

            return $clearText;
        } catch (Exception $e) {
            error_log("Decryption error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Generates secure IV for AES encryption
     * 
     * @return string Fixed IV for consistency
     */
    private function getIV(): string
    {
        return chr(0x49) . chr(0x76) . chr(0x61) . chr(0x62) . chr(0x20) . chr(0x4d) .
            chr(0x65) . chr(0x64) . chr(0x76) . chr(0x65) . chr(0x76) . chr(0x6e) .
            chr(0x65) . chr(0x6e) . chr(0x76) . chr(0x76);
    }

    /**
     * Decrypts AES data from client using secret key
     * 
     * @param string $encrypted Base64 encoded encrypted data
     * @return string|null Decrypted data or null on failure
     * @throws RuntimeException if decryption fails
     */
    private function aesDecryptFromClient(string $encrypted): ?string
    {
        try {
            if (empty($encrypted)) {
                throw new InvalidArgumentException('Encrypted data cannot be empty');
            }

            if (!defined('SECRET_KEY') || empty(SECRET_KEY)) {
                throw new RuntimeException('SECRET_KEY not defined');
            }

            $hash = hash("sha256", SECRET_KEY, true);
            $key = substr($hash, 0, 32);
            $secretKey = base64_encode($key);
            $secretKey = substr($secretKey, 0, 32);

            $encryptedBytes = base64_decode($encrypted);
            if ($encryptedBytes === false) {
                throw new RuntimeException('Failed to decode encrypted data');
            }

            if (strlen($encryptedBytes) < 16) {
                throw new RuntimeException('Encrypted data too short');
            }

            $iv = substr($encryptedBytes, 0, 16);
            $encryptedData = substr($encryptedBytes, 16);

            $decryptedData = openssl_decrypt($encryptedData, self::AES_METHOD, $secretKey, OPENSSL_RAW_DATA, $iv);
            if ($decryptedData === false) {
                throw new RuntimeException('AES decryption failed');
            }

            return $decryptedData;
        } catch (Exception $e) {
            error_log("AES client decryption error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Decrypts AES data using session ID
     * 
     * @param string $encrypted Base64 encoded encrypted data
     * @param string $sessionId Session ID for key derivation
     * @return string|null Decrypted data or null on failure
     * @throws RuntimeException if decryption fails
     */
    public function aesDecrypt(string $encrypted, string $sessionId): ?string
    {
        try {
            if (empty($encrypted) || empty($sessionId)) {
                throw new InvalidArgumentException('Encrypted data and session ID cannot be empty');
            }

            $iv = $this->getIV();
            $password = substr(hash('sha256', $sessionId, true), 0, 32);

            $decryptedData = openssl_decrypt(
                base64_decode($encrypted),
                self::AES_METHOD,
                $password,
                OPENSSL_RAW_DATA,
                $iv
            );

            if ($decryptedData === false) {
                throw new RuntimeException('AES decryption failed');
            }

            return $decryptedData;
        } catch (Exception $e) {
            error_log("AES decryption error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Encrypts data using AES with session ID
     * 
     * @param string $data Data to encrypt
     * @param string $sessionId Session ID for key derivation
     * @return string|null Base64 encoded encrypted data or null on failure
     * @throws RuntimeException if encryption fails
     */
    public function aesEncrypt(string $data, string $sessionId): ?string
    {
        try {
            if (empty($data) || empty($sessionId)) {
                throw new InvalidArgumentException('Data and session ID cannot be empty');
            }

            $iv = $this->getIV();
            $password = substr(hash('sha256', $sessionId, true), 0, 32);

            $encryptedData = openssl_encrypt(
                $data,
                self::AES_METHOD,
                $password,
                OPENSSL_RAW_DATA,
                $iv
            );

            if ($encryptedData === false) {
                throw new RuntimeException('AES encryption failed');
            }

            return base64_encode($encryptedData);
        } catch (Exception $e) {
            error_log("AES encryption error: " . $e->getMessage());
            return null;
        }
    }

    /**
     * Checks and starts session for dynamic keys
     * 
     * @param string|null $sessionId Session ID
     * @return bool True if session is valid
     */
    public function checkSession(?string $sessionId): bool
    {
        try {
            if (!self::STATIC_KEYS && !empty($sessionId)) {
                session_id($sessionId);
                session_start();
                return true;
            }

            return true;
        } catch (Exception $e) {
            error_log("Session check error: " . $e->getMessage());
            return false;
        }
    }

    /**
     * Handles key generation request
     * 
     * @param string|null $sessionId Session ID for dynamic keys
     * @return void
     */
    public function handleKeyGeneration(?string $sessionId): void
    {
        try {
            if (!$this->checkSession($sessionId)) {
                http_response_code(400);
                echo 'Invalid session';
                return;
            }

            $publicKey = $this->generateKeyPair();
            if ($publicKey === null) {
                http_response_code(500);
                echo 'Key generation failed';
                return;
            }

            EchoWithPrefix($publicKey);
        } catch (Exception $e) {
            error_log("Key generation request error: " . $e->getMessage());
            http_response_code(500);
            echo 'Internal server error';
        }
    }

    /**
     * Cleanup resources
     */
    public function __destruct()
    {
        if (isset($this->functions)) {
            $this->functions->cleanup(null, null);
        }
    }
}

// Handle key generation request
if (isset($_POST['keygen'])) {
    try {
        $sessionId = $_POST['session_id'] ?? null;

        $securityHandler = new SecurityHandler();
        $securityHandler->handleKeyGeneration($sessionId);
    } catch (Exception $e) {
        error_log("Security handler error: " . $e->getMessage());
        http_response_code(500);
        echo 'Service unavailable';
    }

    exit();
}

// Legacy function wrappers for backward compatibility
function generateKeyPair(): ?string
{
    $handler = new SecurityHandler();
    return $handler->generateKeyPair();
}

function encryptText(string $clearText): ?string
{
    $handler = new SecurityHandler();
    return $handler->encrypt($clearText);
}

function decryptText(string $encrypted): ?string
{
    $handler = new SecurityHandler();
    return $handler->decrypt($encrypted);
}

function decrypt(string $encrypted): ?string
{
    $handler = new SecurityHandler();
    return $handler->decrypt($encrypted);
}

function AESdecrypt(string $encrypted, string $sid): ?string
{
    $handler = new SecurityHandler();
    return $handler->aesDecrypt($encrypted, $sid);
}

function AESencrypt(string $decrypted, string $sid): ?string
{
    $handler = new SecurityHandler();
    return $handler->aesEncrypt($decrypted, $sid);
}

function CheckSession(?string $sid): bool
{
    $handler = new SecurityHandler();
    return $handler->checkSession($sid);
}
