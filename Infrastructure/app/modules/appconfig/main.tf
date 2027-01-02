resource "aws_appconfig_application" "ecommerce_appconfig_application" {
  name        = "${var.prefix}-application"
  description = "Ecommerce AppConfig Application"

}

resource "aws_appconfig_environment" "ecommerce_production_environment" {
  name           = "${var.prefix}-environment"
  description    = "Ecommerce AppConfig Production Environment"
  application_id = aws_appconfig_application.ecommerce_appconfig_application.id

  /* monitor {
    alarm_arn      = aws_cloudwatch_metric_alarm.example.arn
    alarm_role_arn = aws_iam_role.example.arn
  }
*/

}


resource "aws_appconfig_configuration_profile" "ecommerce_configuration_profile" {
  application_id = aws_appconfig_application.ecommerce_appconfig_application.id
  description    = "Ecommerce Configuration Profile"
  name           = "${var.prefix}-configuration-profile"
  location_uri   = "hosted"

  validator {
    type = "JSON_SCHEMA"

    content = jsonencode({
      "$schema" : "http://json-schema.org/draft-04/schema#",
      "type" : "object",
      "properties" : {
        "Database" : {
          "type" : "object",
          "properties" : {
            "Host" : { "type" : "string", "minLength" : 1 },
            "Name" : { "type" : "string", "minLength" : 1 },
            "MaxPoolSize" : { "type" : "integer", "minimum" : 1, "maximum" : 1000 }
          },
          "required" : ["Host", "Name", "MaxPoolSize"],
          "additionalProperties" : false
        },
        "FeatureFlags" : {
          "type" : "object",
          "properties" : {
            "EnableDiscounts" : { "type" : "boolean" }
          },
          "required" : ["EnableDiscounts"],
          "additionalProperties" : false
        },
        "Logging" : {
          "type" : "object",
          "properties" : {
            "LogLevel" : {
              "type" : "object",
              "properties" : {
                "Default" : {
                  "type" : "string",
                  "enum" : ["Trace", "Debug", "Information", "Warning", "Error", "Critical", "None"]
                },
                "Microsoft.AspNetCore" : {
                  "type" : "string",
                  "enum" : ["Trace", "Debug", "Information", "Warning", "Error", "Critical", "None"]
                }
              },
              "required" : ["Default"]
            }
          },
          "required" : ["LogLevel"]
        },
        "AllowedHosts" : { "type" : "string" },
        "JWT" : {
          "type" : "object",
          "properties" : {
            "Issuer" : { "type" : "string", "minLength" : 1 },
            "Audience" : { "type" : "string", "minLength" : 1 },
            "DurationInHours" : { "type" : "number", "minimum" : 0 }
          },
          "required" : ["Issuer", "Audience", "DurationInHours"],
          "additionalProperties" : false
        },
        "LogFilePath" : { "type" : "string" }
      },
      "required" : ["Database", "FeatureFlags", "Logging", "AllowedHosts", "JWT", "LogFilePath"]

    })
  }


}

resource "aws_appconfig_hosted_configuration_version" "version_1" {
  application_id           = aws_appconfig_application.ecommerce_appconfig_application.id
  configuration_profile_id = aws_appconfig_configuration_profile.ecommerce_configuration_profile.configuration_profile_id
  description              = "Ecommerce Hosted Configuration Version_1"
  content_type             = "application/json"

  content = jsonencode({
    Database = {
      Host        = var.database_address
      Name        = "TempEcommerce"
      MaxPoolSize = 20
    }
    FeatureFlags = {
      EnableDiscounts = true
    }
    Logging = {
      LogLevel = {
        Default                = "Information"
        "Microsoft.AspNetCore" = "Warning"
      }
    }
    AllowedHosts = "*"
    JWT = {
      Issuer          = "ZoheeryProvider"
      Audience        = "Mekky&MalekConsumer"
      DurationInHours = 1
    }
    LogFilePath = "Logs/log-.txt"
  })
}



resource "aws_appconfig_deployment" "ecommerce_deployment_v1_production" {
  application_id           = aws_appconfig_application.ecommerce_appconfig_application.id
  configuration_profile_id = aws_appconfig_configuration_profile.ecommerce_configuration_profile.configuration_profile_id
  configuration_version    = aws_appconfig_hosted_configuration_version.version_1.version_number
  deployment_strategy_id   = "AppConfig.AllAtOnce"
  description              = "Ecommerce deployment version 1 to production environment"
  environment_id           = aws_appconfig_environment.ecommerce_production_environment.environment_id
  #kms_key_identifier       = aws_kms_key.ecommerce_kms_key.arn

}