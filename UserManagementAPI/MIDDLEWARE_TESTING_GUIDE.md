# Middleware Testing Guide

## 🧪 Comprehensive Middleware Testing for UserManagementAPI

### **Middleware Implementation Summary**
✅ **Error Handling Middleware** - Catches unhandled exceptions and returns consistent JSON errors  
✅ **Authentication Middleware** - Validates tokens and enforces authentication  
✅ **Logging Middleware** - Logs all requests and responses for auditing  

### **Middleware Order Configuration**
```
1. GlobalExceptionMiddleware (First - catches all exceptions)
2. TokenAuthenticationMiddleware (Second - validates authentication)
3. RequestResponseLoggingMiddleware (Last - logs after authentication)
```

---

## 🔧 **Pre-Testing Setup**

### **1. Build and Run the Application**
```bash
cd "d:\C#learning\9.9assignment\UserManagementAPI"
dotnet build
dotnet run
```

### **2. Valid Demo Tokens for Testing**
- **Admin Token**: `demo-admin-token-123` (Full access)
- **User Token**: `demo-user-token-456` (Standard user)
- **ReadOnly Token**: `demo-readonly-token-789` (Read-only access)

### **3. Authentication Methods Supported**
- `Authorization: Bearer <token>` header
- `X-API-Token: <token>` custom header  
- `?token=<token>` query parameter

### **4. Excluded Paths (No Authentication Required)**
- `/` (Welcome page)
- `/health` (Health check)
- `/openapi` (API documentation)

---

## 🧪 **Testing Scenarios**

### **Phase 1: Public Endpoint Testing**
Test that excluded paths work without authentication:

1. **Welcome Endpoint**: `GET /`
   - **Expected**: 200 OK with welcome message and demo tokens
   - **Middleware Active**: Logging only (no auth required)

2. **Health Check**: `GET /health`
   - **Expected**: 200 OK with health status
   - **Middleware Active**: Logging only (no auth required)

### **Phase 2: Authentication Testing**
Test the authentication middleware behavior:

3. **No Token Provided**: `GET /api/users`
   - **Expected**: 401 Unauthorized
   - **Response**: JSON error with "Authentication token is required"

4. **Invalid Token**: `Authorization: Bearer invalid-token-123`
   - **Expected**: 401 Unauthorized
   - **Response**: JSON error with "Invalid token format or unauthorized token"

5. **Expired Token**: `Authorization: Bearer expired-token-test`
   - **Expected**: 401 Unauthorized
   - **Response**: JSON error with "Token has expired"

6. **Valid Admin Token**: `Authorization: Bearer demo-admin-token-123`
   - **Expected**: 200 OK with user data
   - **User Context**: admin user with admin/user roles

7. **Custom Header Auth**: `X-API-Token: demo-user-token-456`
   - **Expected**: 200 OK with user data
   - **Auth Method**: Custom header validation

8. **Query Parameter Auth**: `GET /api/users?token=demo-readonly-token-789`
   - **Expected**: 200 OK with user data
   - **Auth Method**: Query parameter validation

### **Phase 3: Error Handling Testing**
Test the global exception middleware:

9. **Validation Error**: Invalid user data
   - **Expected**: 400 Bad Request
   - **Response**: Structured JSON with validation details

10. **Business Logic Error**: Duplicate email
    - **Expected**: 400 Bad Request
    - **Response**: JSON with "BusinessLogicError" type

11. **Not Found Error**: Non-existent user ID
    - **Expected**: 404 Not Found
    - **Response**: JSON with "ResourceNotFound" type

12. **Malformed JSON**: Invalid request body
    - **Expected**: 400 Bad Request
    - **Response**: Graceful error handling

### **Phase 4: Logging Verification**
Test the request/response logging middleware:

13. **Request Logging**: Check logs contain:
    - HTTP method (GET, POST, PUT, DELETE)
    - Request path (/api/users, /api/users/1)
    - Query strings
    - User-Agent headers
    - Remote IP address
    - Content-Type and Content-Length

14. **Response Logging**: Check logs contain:
    - HTTP status codes (200, 400, 401, 404, 500)
    - Response content type
    - Response duration in milliseconds
    - Request ID for correlation

15. **Security Logging**: Verify sensitive data is redacted:
    - Authorization headers show "[REDACTED]"
    - Request bodies with passwords/tokens are sanitized
    - Error responses don't expose sensitive information

### **Phase 5: Performance and Load Testing**
Test middleware performance:

16. **Rapid Successive Requests**: Multiple concurrent requests
    - **Expected**: All requests handled correctly
    - **Verify**: Unique request IDs in logs
    - **Check**: No request mixing or corruption

17. **Large Request Bodies**: Test with oversized data
    - **Expected**: Request body truncated in logs
    - **Verify**: Performance remains acceptable

---

## 📊 **Expected Log Output Examples**

### **Successful Request Log**:
```
[INFO] Incoming Request [abc12345]: GET /api/users | UserAgent: PostmanTest/1.0 | RemoteIP: ::1 | ContentType: null | ContentLength: null | Body: [Empty]
[INFO] Outgoing Response [abc12345]: 200 | ContentType: application/json | ContentLength: 1234 | Duration: 45ms | Body: [Truncated JSON response]
```

### **Authentication Failure Log**:
```
[WARN] Authentication failed: No token provided for /api/users
[INFO] Outgoing Response [def67890]: 401 | ContentType: application/json | Duration: 12ms | Body: [Error response - content redacted for security]
```

### **Exception Handling Log**:
```
[ERROR] Unhandled exception occurred. RequestId: ghi11121, Path: /api/users, Method: POST, User: admin
[ERROR] Exception details: InvalidOperationException - A user with email 'test@example.com' already exists.
[INFO] Outgoing Response [ghi11121]: 400 | ContentType: application/json | Duration: 23ms | Body: [Error response - content redacted for security]
```

---

## ✅ **Testing Checklist**

### **Error Handling Middleware**:
- [ ] Catches all unhandled exceptions
- [ ] Returns consistent JSON error responses
- [ ] Provides appropriate HTTP status codes
- [ ] Includes request ID for tracing
- [ ] Logs detailed error information
- [ ] Doesn't expose sensitive data in production

### **Authentication Middleware**:
- [ ] Validates Bearer tokens correctly
- [ ] Supports custom header authentication
- [ ] Supports query parameter authentication
- [ ] Returns 401 for missing tokens
- [ ] Returns 401 for invalid tokens
- [ ] Excludes public paths from authentication
- [ ] Sets user context for valid tokens

### **Logging Middleware**:
- [ ] Logs all incoming requests with method and path
- [ ] Logs all outgoing responses with status codes
- [ ] Includes request duration in logs
- [ ] Provides unique request IDs for correlation
- [ ] Redacts sensitive information
- [ ] Handles large request/response bodies appropriately

### **Middleware Integration**:
- [ ] Correct middleware order maintained
- [ ] No conflicts between middleware components
- [ ] Performance remains acceptable under load
- [ ] All endpoints work correctly with middleware stack

---

## 🚨 **Troubleshooting Common Issues**

### **Authentication Not Working**:
- Verify token format (no spaces, correct length)
- Check if path is in excluded paths list
- Ensure proper Authorization header format
- Verify middleware order in Program.cs

### **Logging Not Appearing**:
- Check log level configuration
- Verify logging provider is configured
- Ensure middleware is registered in pipeline
- Check console output for development environment

### **Error Handling Not Consistent**:
- Verify GlobalExceptionMiddleware is first in pipeline
- Check exception types being thrown
- Ensure middleware catches all exceptions
- Verify JSON serialization settings

---

## 📈 **Success Criteria**

### **All Tests Pass When**:
1. ✅ Public endpoints work without authentication
2. ✅ Protected endpoints require valid tokens
3. ✅ Invalid tokens return 401 responses
4. ✅ All exceptions return structured JSON errors
5. ✅ All requests/responses are logged with proper details
6. ✅ Sensitive information is properly redacted
7. ✅ Performance remains acceptable under normal load
8. ✅ Middleware components work together seamlessly

**Your UserManagementAPI middleware stack is now enterprise-ready! 🚀**