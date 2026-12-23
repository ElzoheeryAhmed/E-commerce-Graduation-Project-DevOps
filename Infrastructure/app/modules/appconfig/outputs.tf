output "appconfig_application_id" {
  value = aws_appconfig_application.ecommerce_appconfig_application.id
}
output "appconfig_environment_id" {
  value = aws_appconfig_environment.ecommerce_production_environment.environment_id
}
output "appconfig_profile_id" {
  value = aws_appconfig_configuration_profile.ecommerce_configuration_profile.configuration_profile_id
}