# ZAP Scanning Report

ZAP by [Checkmarx](https://checkmarx.com/).


## Summary of Alerts

| Risk Level | Number of Alerts |
| --- | --- |
| High | 0 |
| Medium | 0 |
| Low | 3 |
| Informational | 3 |




## Insights

| Level | Reason | Site | Description | Statistic |
| --- | --- | --- | --- | --- |
| Low | Warning |  | ZAP errors logged - see the zap.log file for details | 11    |
| Info | Informational |  | Percentage of network failures | 1 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of responses with status code 2xx | 5 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of responses with status code 4xx | 94 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of endpoints with content type application/json | 7 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of endpoints with content type application/problem+json | 85 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of endpoints with content type text/html | 7 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of endpoints with method GET | 67 % |
| Info | Informational | https://127.0.0.1:8081 | Percentage of endpoints with method POST | 32 % |
| Info | Informational | https://127.0.0.1:8081 | Count of total endpoints | 40    |







## Alerts

| Name | Risk Level | Number of Instances |
| --- | --- | --- |
| Cookie No HttpOnly Flag | Low | 4 |
| Strict-Transport-Security Header Not Set | Low | Systemic |
| Unexpected Content-Type was returned | Low | 4 |
| A Client Error response code was returned by the server | Informational | 34 |
| Re-examine Cache-control Directives | Informational | 3 |
| Session Management Response Identified | Informational | 8 |




## Alert Detail



### [ Cookie No HttpOnly Flag ](https://www.zaproxy.org/docs/alerts/10010/)



##### Low (Medium)

### Description

A cookie has been set without the HttpOnly flag, which means that the cookie can be accessed by JavaScript. If a malicious script can be run on this page then the cookie will be accessible and can be transmitted to another site. If this is a session cookie then session hijacking may be possible.

* URL: https://127.0.0.1:8081/api/v1/access/me
  * Node Name: `https://127.0.0.1:8081/api/v1/access/me`
  * Method: `GET`
  * Parameter: `__Host-XSRF-TOKEN`
  * Attack: ``
  * Evidence: `Set-Cookie: __Host-XSRF-TOKEN`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in-options
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in-options`
  * Method: `GET`
  * Parameter: `__Host-XSRF-TOKEN`
  * Attack: ``
  * Evidence: `Set-Cookie: __Host-XSRF-TOKEN`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users`
  * Method: `GET`
  * Parameter: `__Host-XSRF-TOKEN`
  * Attack: ``
  * Evidence: `Set-Cookie: __Host-XSRF-TOKEN`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/health
  * Node Name: `https://127.0.0.1:8081/api/v1/health`
  * Method: `GET`
  * Parameter: `__Host-XSRF-TOKEN`
  * Attack: ``
  * Evidence: `Set-Cookie: __Host-XSRF-TOKEN`
  * Other Info: ``


Instances: 4

### Solution

Ensure that the HttpOnly flag is set for all cookies.

### Reference


* [ https://owasp.org/www-community/HttpOnly ](https://owasp.org/www-community/HttpOnly)


#### CWE Id: [ 1004 ](https://cwe.mitre.org/data/definitions/1004.html)


#### WASC Id: 13

#### Source ID: 3

### [ Strict-Transport-Security Header Not Set ](https://www.zaproxy.org/docs/alerts/10035/)



##### Low (High)

### Description

HTTP Strict Transport Security (HSTS) is a web security policy mechanism whereby a web server declares that complying user agents (such as a web browser) are to interact with it using only secure HTTPS connections (i.e. HTTP layered over TLS/SSL). HSTS is an IETF standards track protocol and is specified in RFC 6797.

* URL: https://127.0.0.1:8081/api/v1/access/me
  * Node Name: `https://127.0.0.1:8081/api/v1/access/me`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: ``
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in-options
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in-options`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: ``
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/provider%3FreturnUrl=returnUrl
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/provider (returnUrl)`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: ``
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/health
  * Node Name: `https://127.0.0.1:8081/api/v1/health`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: ``
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/disable
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/disable ()({version})`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: ``
  * Other Info: ``

Instances: Systemic


### Solution

Ensure that your web server, application server, load balancer, etc. is configured to enforce Strict-Transport-Security.

### Reference


* [ https://cheatsheetseries.owasp.org/cheatsheets/HTTP_Strict_Transport_Security_Cheat_Sheet.html ](https://cheatsheetseries.owasp.org/cheatsheets/HTTP_Strict_Transport_Security_Cheat_Sheet.html)
* [ https://owasp.org/www-community/Security_Headers ](https://owasp.org/www-community/Security_Headers)
* [ https://en.wikipedia.org/wiki/HTTP_Strict_Transport_Security ](https://en.wikipedia.org/wiki/HTTP_Strict_Transport_Security)
* [ https://caniuse.com/stricttransportsecurity ](https://caniuse.com/stricttransportsecurity)
* [ https://datatracker.ietf.org/doc/html/rfc6797 ](https://datatracker.ietf.org/doc/html/rfc6797)


#### CWE Id: [ 319 ](https://cwe.mitre.org/data/definitions/319.html)


#### WASC Id: 15

#### Source ID: 3

### [ Unexpected Content-Type was returned ](https://www.zaproxy.org/docs/alerts/100001/)



##### Low (High)

### Description

A Content-Type of text/html was returned by the server.
This is not one of the types expected to be returned by an API.
Raised by the 'Alert on Unexpected Content Types' script

* URL: https://127.0.0.1:8081
  * Node Name: `https://127.0.0.1:8081`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `text/html`
  * Other Info: ``
* URL: https://127.0.0.1:8081/
  * Node Name: `https://127.0.0.1:8081/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `text/html`
  * Other Info: ``
* URL: https://127.0.0.1:8081/7624841764565791122
  * Node Name: `https://127.0.0.1:8081/7624841764565791122`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `text/html`
  * Other Info: ``
* URL: https://127.0.0.1:8081/8313757795817248227
  * Node Name: `https://127.0.0.1:8081/8313757795817248227`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `text/html`
  * Other Info: ``


Instances: 4

### Solution



### Reference




#### Source ID: 4

### [ A Client Error response code was returned by the server ](https://www.zaproxy.org/docs/alerts/100000/)



##### Informational (High)

### Description

A response code of 404 was returned by the server.
This may indicate that the application is failing to handle unexpected input correctly.
Raised by the 'Alert on HTTP Response Code Error' script

* URL: https://127.0.0.1:8081/api
  * Node Name: `https://127.0.0.1:8081/api`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/
  * Node Name: `https://127.0.0.1:8081/api/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/2091838277238655444
  * Node Name: `https://127.0.0.1:8081/api/2091838277238655444`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1
  * Node Name: `https://127.0.0.1:8081/api/v1`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/
  * Node Name: `https://127.0.0.1:8081/api/v1/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/613882491690123424
  * Node Name: `https://127.0.0.1:8081/api/v1/613882491690123424`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access
  * Node Name: `https://127.0.0.1:8081/api/v1/access`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/6588460209318625469
  * Node Name: `https://127.0.0.1:8081/api/v1/access/6588460209318625469`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/actuator/health
  * Node Name: `https://127.0.0.1:8081/api/v1/access/actuator/health`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/8865673914579681955
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/8865673914579681955`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/provider%3FreturnUrl=returnUrl
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/provider (returnUrl)`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/provider/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/provider/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `403`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `403`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/5679208584638701868
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/5679208584638701868`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/7212985559447433982
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/7212985559447433982`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `404`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-out
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-out`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-out/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-out/`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/disable
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/disable ()({version})`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/disable/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/disable/ ()({version})`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/enable
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/enable ()({version})`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/users/id/enable/
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/enable/ ()({version})`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/computeMetadata/v1/
  * Node Name: `https://127.0.0.1:8081/computeMetadata/v1/`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/latest/meta-data/
  * Node Name: `https://127.0.0.1:8081/latest/meta-data/`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/metadata/instance
  * Node Name: `https://127.0.0.1:8081/metadata/instance`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/metadata/v1
  * Node Name: `https://127.0.0.1:8081/metadata/v1`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/opc/v1/instance/
  * Node Name: `https://127.0.0.1:8081/opc/v1/instance/`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/opc/v2/instance/
  * Node Name: `https://127.0.0.1:8081/opc/v2/instance/`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``
* URL: https://127.0.0.1:8081/openstack/latest/meta_data.json
  * Node Name: `https://127.0.0.1:8081/openstack/latest/meta_data.json`
  * Method: `POST`
  * Parameter: ``
  * Attack: ``
  * Evidence: `400`
  * Other Info: ``


Instances: 34

### Solution



### Reference



#### CWE Id: [ 388 ](https://cwe.mitre.org/data/definitions/388.html)


#### WASC Id: 20

#### Source ID: 4

### [ Re-examine Cache-control Directives ](https://www.zaproxy.org/docs/alerts/10015/)



##### Informational (Low)

### Description

The cache-control header has not been set properly or is missing, allowing the browser and proxies to cache content. For static assets like css, js, or image files this might be intended, however, the resources should be reviewed to ensure that no sensitive content will be cached.

* URL: https://127.0.0.1:8081/api/v1/access/me
  * Node Name: `https://127.0.0.1:8081/api/v1/access/me`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-cache,no-store`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/access/sign-in-options
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in-options`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-cache,no-store`
  * Other Info: ``
* URL: https://127.0.0.1:8081/api/v1/health
  * Node Name: `https://127.0.0.1:8081/api/v1/health`
  * Method: `GET`
  * Parameter: `cache-control`
  * Attack: ``
  * Evidence: `no-cache,no-store`
  * Other Info: ``


Instances: 3

### Solution

For secure content, ensure the cache-control HTTP header is set with "no-cache, no-store, must-revalidate". If an asset should be cached consider setting the directives "public, max-age, immutable".

### Reference


* [ https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching ](https://cheatsheetseries.owasp.org/cheatsheets/Session_Management_Cheat_Sheet.html#web-content-caching)
* [ https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control ](https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Cache-Control)
* [ https://grayduck.mn/2021/09/13/cache-control-recommendations/ ](https://grayduck.mn/2021/09/13/cache-control-recommendations/)


#### CWE Id: [ 525 ](https://cwe.mitre.org/data/definitions/525.html)


#### WASC Id: 13

#### Source ID: 3

### [ Session Management Response Identified ](https://www.zaproxy.org/docs/alerts/10112/)



##### Informational (Medium)

### Description

The given response has been identified as containing a session management token. The 'Other Info' field contains a set of header tokens that can be used in the Header Based Session Management Method. If the request is in a context which has a Session Management Method set to "Auto-Detect" then this rule will change the session management to use the tokens identified.

* URL: https://127.0.0.1:8081/api/v1/access/me
  * Node Name: `https://127.0.0.1:8081/api/v1/access/me`
  * Method: `GET`
  * Parameter: `__Host-crm-antiforgery`
  * Attack: ``
  * Evidence: `__Host-crm-antiforgery`
  * Other Info: `cookie:__Host-crm-antiforgery
cookie:__Host-XSRF-TOKEN
cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/sign-in-options
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in-options`
  * Method: `GET`
  * Parameter: `__Host-crm-antiforgery`
  * Attack: ``
  * Evidence: `__Host-crm-antiforgery`
  * Other Info: `cookie:__Host-crm-antiforgery
cookie:__Host-XSRF-TOKEN
cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/sign-in/provider%3FreturnUrl=returnUrl
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-in/provider (returnUrl)`
  * Method: `GET`
  * Parameter: `__Host-crm-session`
  * Attack: ``
  * Evidence: `__Host-crm-session`
  * Other Info: `cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/users
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users`
  * Method: `GET`
  * Parameter: `__Host-crm-antiforgery`
  * Attack: ``
  * Evidence: `__Host-crm-antiforgery`
  * Other Info: `cookie:__Host-crm-antiforgery
cookie:__Host-XSRF-TOKEN
cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/health
  * Node Name: `https://127.0.0.1:8081/api/v1/health`
  * Method: `GET`
  * Parameter: `__Host-crm-antiforgery`
  * Attack: ``
  * Evidence: `__Host-crm-antiforgery`
  * Other Info: `cookie:__Host-crm-antiforgery
cookie:__Host-XSRF-TOKEN
cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/sign-out
  * Node Name: `https://127.0.0.1:8081/api/v1/access/sign-out`
  * Method: `POST`
  * Parameter: `__Host-crm-session`
  * Attack: ``
  * Evidence: `__Host-crm-session`
  * Other Info: `cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/users/id/disable
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/disable ()({version})`
  * Method: `POST`
  * Parameter: `__Host-crm-session`
  * Attack: ``
  * Evidence: `__Host-crm-session`
  * Other Info: `cookie:__Host-crm-session`
* URL: https://127.0.0.1:8081/api/v1/access/users/id/enable
  * Node Name: `https://127.0.0.1:8081/api/v1/access/users/id/enable ()({version})`
  * Method: `POST`
  * Parameter: `__Host-crm-session`
  * Attack: ``
  * Evidence: `__Host-crm-session`
  * Other Info: `cookie:__Host-crm-session`


Instances: 8

### Solution

This is an informational alert rather than a vulnerability and so there is nothing to fix.

### Reference


* [ https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/ ](https://www.zaproxy.org/docs/desktop/addons/authentication-helper/session-mgmt-id/)



#### Source ID: 3


