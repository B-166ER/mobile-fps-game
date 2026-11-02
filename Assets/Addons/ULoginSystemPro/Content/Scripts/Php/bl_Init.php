<?php

/**
 * Server Initialization Handler
 * 
 * Provides server initialization data including:
 * - Current server time
 * - Client IP address detection
 * - Game version information
 * 
 * @version 2.5.0
 * @author Lovatto
 */

declare(strict_types=1);

header('Access-Control-Allow-Origin: *');
header('Content-Type: text/plain; charset=utf-8');

require_once "bl_Common.php";

/**
 * Server initialization handler class
 */
class InitializationHandler
{
    /**
     * List of headers to check for client IP in order of preference
     */
    private const IP_HEADERS = [
        'HTTP_CF_CONNECTING_IP',     // Cloudflare
        'HTTP_CLIENT_IP',            // Proxy
        'HTTP_X_FORWARDED_FOR',      // Load balancer/proxy
        'HTTP_X_FORWARDED',          // Proxy
        'HTTP_X_CLUSTER_CLIENT_IP',  // Cluster
        'HTTP_FORWARDED_FOR',        // Proxy
        'HTTP_FORWARDED',            // Proxy
        'REMOTE_ADDR'                // Standard
    ];

    /**
     * Gets the real client IP address from various headers
     * 
     * @return string The client IP address or 'UNKNOWN' if not found
     */
    private function getClientIP(): string
    {
        foreach (self::IP_HEADERS as $header) {
            $ip = $this->getEnvironmentVariable($header);
            if ($ip !== null && $this->isValidIP($ip)) {
                // Handle comma-separated IPs (X-Forwarded-For can contain multiple IPs)
                if (strpos($ip, ',') !== false) {
                    $ips = array_map('trim', explode(',', $ip));
                    foreach ($ips as $singleIP) {
                        if ($this->isValidIP($singleIP) && !$this->isPrivateIP($singleIP)) {
                            return $singleIP;
                        }
                    }
                    // If no public IP found, return the first valid one
                    return $ips[0];
                }
                return $ip;
            }
        }

        return 'UNKNOWN';
    }

    /**
     * Safely gets environment variable
     * 
     * @param string $key The environment variable key
     * @return string|null The environment variable value or null if not set
     */
    private function getEnvironmentVariable(string $key): ?string
    {
        $value = $_SERVER[$key] ?? getenv($key);
        return ($value !== false && $value !== '') ? $value : null;
    }

    /**
     * Validates IP address format
     * 
     * @param string $ip The IP address to validate
     * @return bool True if IP is valid
     */
    private function isValidIP(string $ip): bool
    {
        return filter_var($ip, FILTER_VALIDATE_IP, FILTER_FLAG_NO_PRIV_RANGE | FILTER_FLAG_NO_RES_RANGE) !== false
            || filter_var($ip, FILTER_VALIDATE_IP) !== false;
    }

    /**
     * Checks if IP is a private/local address
     * 
     * @param string $ip The IP address to check
     * @return bool True if IP is private
     */
    private function isPrivateIP(string $ip): bool
    {
        return filter_var($ip, FILTER_VALIDATE_IP, FILTER_FLAG_NO_PRIV_RANGE | FILTER_FLAG_NO_RES_RANGE) === false;
    }

    /**
     * Gets the current server timestamp
     * 
     * @return int Current Unix timestamp
     */
    private function getServerTime(): int
    {
        return time();
    }

    /**
     * Sanitizes output data
     * 
     * @param string $data The data to sanitize
     * @return string The sanitized data
     */
    private function sanitizeOutput(string $data): string
    {
        return htmlspecialchars($data, ENT_QUOTES, 'UTF-8');
    }

    /**
     * Handles time-only requests
     * 
     * @return void
     */
    private function handleTimeRequest(): void
    {
        echo $this->getServerTime();
    }

    /**
     * Handles full initialization request
     * 
     * @return void
     */
    private function handleFullInitRequest(): void
    {
        $clientIP = $this->getClientIP();
        $gameVersion = GAME_VERSION;
        $serverTime = $this->getServerTime();

        // Sanitize output to prevent any potential XSS
        $clientIP = $this->sanitizeOutput($clientIP);
        $gameVersion = $this->sanitizeOutput($gameVersion);

        echo "{$clientIP}|{$gameVersion}|{$serverTime}";
    }

    /**
     * Main method to handle initialization requests
     * 
     * @return void
     */
    public function handleRequest(): void
    {
        try {
            // Check if only time is requested
            if (isset($_GET['time'])) {
                $this->handleTimeRequest();
            } else {
                $this->handleFullInitRequest();
            }
        } catch (Exception $e) {
            error_log("Initialization error: " . $e->getMessage());
            http_response_code(500);
            echo 'ERROR';
        }
    }
}

// Execute initialization
try {
    $initHandler = new InitializationHandler();
    $initHandler->handleRequest();
} catch (Exception $e) {
    error_log("Fatal initialization error: " . $e->getMessage());
    http_response_code(500);
    echo 'SERVICE_UNAVAILABLE';
}

exit();
