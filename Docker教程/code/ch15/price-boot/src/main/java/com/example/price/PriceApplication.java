// src/main/java/com/example/price/PriceApplication.java
package com.example.price;

import java.net.InetAddress;
import java.time.LocalDateTime;
import java.util.List;
import java.util.Map;

import org.springframework.boot.SpringApplication;
import org.springframework.boot.autoconfigure.SpringBootApplication;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RestController;

@SpringBootApplication
@RestController
public class PriceApplication {

    record Product(int id, String code, String name, double price) {}

    private final List<Product> products = List.of(
            new Product(1, "P-001", "彩超主机 X5", 680000.00),
            new Product(2, "P-002", "凸阵探头 C5-1", 45000.00),
            new Product(3, "P-003", "耦合剂 250ml", 18.50));

    public static void main(String[] args) {
        SpringApplication.run(PriceApplication.class, args);
    }

    // 健康检查：返回机器名（容器里就是容器 ID）和 Java 版本
    @GetMapping("/api/health")
    public Map<String, String> health() throws Exception {
        return Map.of(
                "status", "ok",
                "machine", InetAddress.getLocalHost().getHostName(),
                "java", System.getProperty("java.version"),
                "time", LocalDateTime.now().withNano(0).toString());
    }

    @GetMapping("/api/products")
    public List<Product> products() {
        return products;
    }
}
