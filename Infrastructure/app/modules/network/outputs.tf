output "vpc_id" {
  value = aws_vpc.vpc.id
}

output "db_subnet_group_name" {
  value = aws_db_subnet_group.database.name
}

output "public_subnet_ids" {
  value = [for s in aws_subnet.public : s.id]
}

output "application_subnet_ids" {
  value = [for s in aws_subnet.application : s.id]
}

output "alb_sg_id" {
  value = aws_security_group.alb.id
}

output "application_sg_id" {
  value = aws_security_group.application.id
}

output "database_sg_id" {
  value = aws_security_group.database.id
}