# ZAP Scanning Report

ZAP by [Checkmarx](https://checkmarx.com/).


## Summary of Alerts

| Risk Level | Number of Alerts |
| --- | --- |
| High | 0 |
| Medium | 0 |
| Low | 0 |
| Informational | 1 |




## Insights

| Level | Reason | Site | Description | Statistic |
| --- | --- | --- | --- | --- |
| Low | Warning |  | ZAP errors logged - see the zap.log file for details | 7    |
| Info | Informational |  | Percentage of network failures | 57 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of responses with status code 2xx | 66 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of responses with status code 4xx | 33 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of endpoints with content type application/problem+json | 50 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of endpoints with content type text/css | 25 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of endpoints with content type text/javascript | 25 % |
| Info | Informational | http://127.0.0.1:8081 | Percentage of endpoints with method GET | 100 % |
| Info | Informational | http://127.0.0.1:8081 | Count of total endpoints | 4    |







## Alerts

| Name | Risk Level | Number of Instances |
| --- | --- | --- |
| Modern Web Application | Informational | 1 |




## Alert Detail



### [ Modern Web Application ](https://www.zaproxy.org/docs/alerts/10109/)



##### Informational (Medium)

### Description

The application appears to be a modern web application. If you need to explore it automatically then the Client Spider may well be more effective than the standard one.

* URL: http://127.0.0.1:8081
  * Node Name: `http://127.0.0.1:8081`
  * Method: `GET`
  * Parameter: ``
  * Attack: ``
  * Evidence: `<script type="module" crossorigin src="/assets/index-CfUP8zYp.js"></script>`
  * Other Info: `No links have been found while there are scripts, which is an indication that this is a modern web application.`


Instances: 1

### Solution

This is an informational alert and so no changes are required.

### Reference




#### Source ID: 3


