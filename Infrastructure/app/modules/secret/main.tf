resource "aws_secretsmanager_secret" "db" {
  name                    = "${var.project_name}/db-password"
  recovery_window_in_days = 0 # so destroy and apply can reuse the name
}

resource "aws_secretsmanager_secret_version" "db" {
  secret_id     = aws_secretsmanager_secret.db.id
  secret_string = var.db_password
}